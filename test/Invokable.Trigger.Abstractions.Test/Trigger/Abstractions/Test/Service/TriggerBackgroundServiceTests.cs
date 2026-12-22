using Invokable;
using Invokable.Service;
using Invokable.Configuration;
using Invokable.Configuration.Module;
using Invokable.TriggerFilter;
using Microsoft.Extensions.Hosting;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test.Service;

public class TriggerBackgroundServiceTests
{
    [Test]
    public async Task Tick_fires_the_job_when_the_trigger_decides_yes()
    {
        var (engine, jobService, triggerService, _, job, _) = CreateEngine();
        var trigger = new FakeTrigger();
        triggerService.Register("job-1", "0", trigger);

        await engine.TickAsync(CancellationToken.None);

        jobService.Verify(service => service.ExecuteAsync(job, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()), Times.Once);
        Assert.That(trigger.Calls, Is.EqualTo(1));
    }

    [Test]
    public async Task Tick_does_not_fire_when_the_trigger_decides_no()
    {
        var (engine, jobService, triggerService, _, _, _) = CreateEngine();
        triggerService.Register("job-1", "0", new FakeTrigger(_ => false));

        await engine.TickAsync(CancellationToken.None);

        jobService.Verify(service => service.ExecuteAsync(It.IsAny<IJob>(), It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()), Times.Never);
    }

    [Test]
    public async Task Tick_stops_at_the_first_veto()
    {
        var (engine, jobService, triggerService, filterService, _, _) = CreateEngine();
        triggerService.Register("job-1", "0", new FakeTrigger());
        var passing = new FakeFilter(true);
        var vetoing = new FakeFilter(false);
        var observer = new FakeFilter(true);
        filterService.Register("job-1", "0", new ITriggerFilter[] { passing, vetoing, observer });

        await engine.TickAsync(CancellationToken.None);

        jobService.Verify(service => service.ExecuteAsync(It.IsAny<IJob>(), It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()), Times.Never);
        Assert.That(passing.Calls, Is.EqualTo(1));
        Assert.That(vetoing.Calls, Is.EqualTo(1));
        Assert.That(observer.Calls, Is.EqualTo(0));
    }

    [Test]
    public async Task Tick_executes_when_every_filter_passes()
    {
        var (engine, jobService, triggerService, filterService, job, _) = CreateEngine();
        triggerService.Register("job-1", "0", new FakeTrigger());
        var first = new FakeFilter(true);
        var second = new FakeFilter(true);
        filterService.Register("job-1", "0", new ITriggerFilter[] { first, second });

        await engine.TickAsync(CancellationToken.None);

        jobService.Verify(service => service.ExecuteAsync(job, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()), Times.Once);
        Assert.That(first.Calls, Is.EqualTo(1));
        Assert.That(second.Calls, Is.EqualTo(1));
    }

    [Test]
    public async Task Tick_skips_a_disabled_job_before_asking_the_trigger()
    {
        var (engine, jobService, triggerService, _, _, _) = CreateEngine();
        var job = new Mock<IJob>();
        job.SetupGet(item => item.Id).Returns("job-1");
        job.SetupGet(item => item.Enabled).Returns(false);
        jobService.Setup(service => service.Find("job-1")).Returns(job.Object);
        var trigger = new FakeTrigger();
        triggerService.Register("job-1", "0", trigger);

        await engine.TickAsync(CancellationToken.None);

        Assert.That(trigger.Calls, Is.EqualTo(0));
        jobService.Verify(service => service.ExecuteAsync(It.IsAny<IJob>(), It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()), Times.Never);
    }

    [Test]
    public async Task Tick_survives_a_failing_trigger()
    {
        var (engine, jobService, triggerService, _, job, _) = CreateEngine();
        var trigger = new FakeTrigger { ThrowOnCall = new InvalidOperationException("boom") };
        triggerService.Register("job-1", "0", trigger);

        await engine.TickAsync(CancellationToken.None);
        jobService.Verify(service => service.ExecuteAsync(It.IsAny<IJob>(), It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()), Times.Never);

        trigger.ThrowOnCall = null;
        await engine.TickAsync(CancellationToken.None);
        jobService.Verify(service => service.ExecuteAsync(job, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()), Times.Once);
    }

    [Test]
    public async Task Tick_survives_a_failing_filter()
    {
        var (engine, jobService, triggerService, filterService, job, _) = CreateEngine();
        triggerService.Register("job-1", "0", new FakeTrigger());
        var filter = new FakeFilter { ThrowOnCall = new InvalidOperationException("boom") };
        filterService.Register("job-1", "0", new ITriggerFilter[] { filter });

        await engine.TickAsync(CancellationToken.None);
        jobService.Verify(service => service.ExecuteAsync(It.IsAny<IJob>(), It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()), Times.Never);

        filter.ThrowOnCall = null;
        await engine.TickAsync(CancellationToken.None);
        jobService.Verify(service => service.ExecuteAsync(job, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()), Times.Once);
    }

    [Test]
    public async Task Tick_removes_the_registrations_of_a_removed_job()
    {
        var (engine, jobService, triggerService, filterService, _, _) = CreateEngine();
        triggerService.Register("job-1", "0", new FakeTrigger());
        filterService.Register("job-1", "0", new ITriggerFilter[] { new FakeFilter() });
        jobService.Setup(service => service.Find("job-1")).Returns((IJob?)null);

        await engine.TickAsync(CancellationToken.None);

        Assert.That(triggerService.Read("job-1"), Is.Empty);
        Assert.That(filterService.Read("job-1", "0"), Is.Empty);
    }

    [Test]
    public async Task The_context_carries_the_job_and_its_last_execution()
    {
        var lastExecution = new Mock<IJobTask>().Object;
        var (engine, _, triggerService, _, job, jobTaskService) = CreateEngine();
        jobTaskService.Setup(service => service.ReadTasksAsync(It.IsAny<IJob>())).ReturnsAsync(new[] { lastExecution });
        var received = new List<TriggerContext>();
        triggerService.Register("job-1", "0", new FakeTrigger(context =>
        {
            received.Add(context);
            return false;
        }));

        await engine.TickAsync(CancellationToken.None);

        Assert.That(received, Has.Count.EqualTo(1));
        Assert.That(received[0].Job, Is.SameAs(job));
        Assert.That(received[0].LastExecution, Is.SameAs(lastExecution));
    }

    [Test]
    public async Task Tick_returns_the_tick_interval_when_no_trigger_is_scheduled()
    {
        var (engine, _, triggerService, _, _, _) = CreateEngine();
        triggerService.Register("job-1", "0", new FakeTrigger());

        var delay = await engine.TickAsync(CancellationToken.None);

        Assert.That(delay, Is.EqualTo(TimeSpan.FromSeconds(1)));
    }

    [Test]
    public async Task Tick_returns_the_delay_until_the_nearest_occurrence()
    {
        var (engine, _, triggerService, _, _, _) = CreateEngine();
        triggerService.Register("job-1", "0", new FakeScheduledTrigger { NextOccurrence = DateTime.UtcNow.AddMilliseconds(200) });

        var delay = await engine.TickAsync(CancellationToken.None);

        Assert.That(delay, Is.GreaterThanOrEqualTo(TimeSpan.FromMilliseconds(50)));
        Assert.That(delay, Is.LessThanOrEqualTo(TimeSpan.FromMilliseconds(200)));
    }

    [Test]
    public async Task The_engine_loop_executes_a_firing_trigger_end_to_end()
    {
        var executed = new TaskCompletionSource();
        var hostBuilder = Host.CreateApplicationBuilder();
        hostBuilder.Services.AddInvokable(configure =>
        {
            configure.ConfigureJobs(jobs => jobs
                .Add((Func<Task>)(async () => executed.TrySetResult()))
                .Id("loop-job")
                .Trigger(scope => scope.AddTrigger(typeof(FakeTrigger))));
            configure.AddInvokableModule<TriggerModule>(module => module.Options.TickInterval = TimeSpan.FromMilliseconds(50));
        });

        using var host = hostBuilder.Build();
        await host.StartAsync();
        try
        {
            await executed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            await host.StopAsync();
        }
    }

    private static (TriggerBackgroundService Engine, Mock<IJobService> JobService, TriggerService TriggerService, TriggerFilterService FilterService, IJob Job, Mock<IJobTaskService> JobTaskService) CreateEngine()
    {
        var job = new Mock<IJob>();
        job.SetupGet(item => item.Id).Returns("job-1");
        job.SetupGet(item => item.Name).Returns("Job 1");
        job.SetupGet(item => item.Enabled).Returns(true);

        var jobService = new Mock<IJobService>();
        jobService.Setup(service => service.Find("job-1")).Returns(job.Object);
        jobService
            .Setup(service => service.ExecuteAsync(job.Object, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .ReturnsAsync(new Mock<IJobTask>().Object);

        var jobTaskService = new Mock<IJobTaskService>();
        jobTaskService.Setup(service => service.ReadTasksAsync(It.IsAny<IJob>())).ReturnsAsync(Array.Empty<IJobTask>());

        var triggerService = new TriggerService();
        var filterService = new TriggerFilterService();
        var engine = new TriggerBackgroundService(triggerService, filterService, jobService.Object, jobTaskService.Object, new TriggerOptions());

        return (engine, jobService, triggerService, filterService, job.Object, jobTaskService);
    }
}
