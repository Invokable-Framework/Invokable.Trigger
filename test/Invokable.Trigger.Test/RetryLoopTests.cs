using Invokable;
using Invokable.Configuration;
using Invokable.Filter;
using Invokable.Service;
using Invokable.Trigger.Configuration;
using Invokable.Trigger.Service;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger.Test;
public class RetryLoopTests
{
    [Test]
    public async Task OnFailure_retries_a_failed_execution_and_MaxExecutions_bounds_the_loop()
    {
        var timeProvider = new TestTimeProvider();
        using var host = CreateHost(timeProvider, configureJobs: jobs => jobs
            .Add<FailingWorker>(worker => worker.RunAsync)
            .Id("retry-demo")
            .Trigger(trigger => trigger.After(TimeSpan.FromSeconds(20)))
            .Trigger(trigger => trigger.OnFailure()
                .MaxExecutions(3, TimeSpan.FromMinutes(10))));

        var feature = await host.Services.GetRequiredService<IJobFeatureService>().GetFeatureAsync<TriggersFeature>("retry-demo");
        Assert.That(feature!.Triggers, Has.Count.EqualTo(2));
        Assert.That(feature.Triggers[0].TriggerType, Is.EqualTo(typeof(AfterTrigger).FullName));
        Assert.That(feature.Triggers[1].TriggerType, Is.EqualTo(typeof(OnFailureTrigger).FullName));
        Assert.That(feature.Triggers[1].Filters.Single().FilterType, Is.EqualTo(typeof(MaxExecutionsFilter).FullName));

        // The ConfigureJob callback of the module runs at host start; the test materializes the registrations itself.
        host.Services.GetRequiredService<TriggerRegistrationService>().Apply("retry-demo", feature);

        var engine = host.Services.GetRequiredService<TriggerEngine>();
        var jobService = host.Services.GetRequiredService<IJobService>();
        var job = jobService.Find("retry-demo")!;

        // The after trigger fires 20 seconds after the registration; the execution fails.
        timeProvider.Now = timeProvider.Now.AddSeconds(21);
        await engine.TickAsync(CancellationToken.None);
        Assert.That(await ReadTasksAsync(host, job), Is.EqualTo(1), "the after trigger ran the job once");
        await WaitUntilFailedAsync(host, job);

        // The on-failure trigger re-runs the failed execution; the max-executions filter admits the retries.
        timeProvider.Now = timeProvider.Now.AddSeconds(1);
        await engine.TickAsync(CancellationToken.None);
        Assert.That(await ReadTasksAsync(host, job), Is.EqualTo(2), "the on-failure trigger re-ran the job");
        await WaitUntilFailedAsync(host, job);

        timeProvider.Now = timeProvider.Now.AddSeconds(1);
        await engine.TickAsync(CancellationToken.None);
        Assert.That(await ReadTasksAsync(host, job), Is.EqualTo(3), "the second retry ran");
        await WaitUntilFailedAsync(host, job);

        // The third retry is vetoed: three executions happened within the window.
        timeProvider.Now = timeProvider.Now.AddSeconds(1);
        await engine.TickAsync(CancellationToken.None);
        Assert.That(await ReadTasksAsync(host, job), Is.EqualTo(3), "the max-executions filter bounded the loop");
    }

    private static async Task WaitUntilFailedAsync(IHost host, IJob job)
    {
        // The executions run in the background; the test waits until the newest task reached its terminal state.
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var tasks = await host.Services.GetRequiredService<IJobTaskService>().ReadTasksAsync(job);
            var newest = tasks.OrderByDescending(task => task.SignalDate).FirstOrDefault();
            if (newest is not null && newest.Status.Status is not (JobTaskStatusEnum.Pending or JobTaskStatusEnum.Running))
            {
                return;
            }

            await Task.Delay(20);
        }

        Assert.Fail("The newest job task did not reach a terminal state in time.");
    }

    private static async Task<int> ReadTasksAsync(IHost host, IJob job)
    {
        var tasks = await host.Services.GetRequiredService<IJobTaskService>().ReadTasksAsync(job);
        return tasks.Count;
    }

    private static IHost CreateHost(TestTimeProvider timeProvider, Action<JobDescriptionCollection>? configureJobs)
    {
        var hostBuilder = Host.CreateApplicationBuilder();

        // The time source must be registered before AddInvokable — the trigger module registers the
        // system source with TryAdd, so a later registration would be ignored.
        hostBuilder.Services.AddSingleton<TimeProvider>(timeProvider);
        hostBuilder.Services.AddInvokable(configure =>
        {
            configure.ConfigureJobs(jobs => configureJobs?.Invoke(jobs));
            configure.AddTriggers();
        });

        return hostBuilder.Build();
    }
}
