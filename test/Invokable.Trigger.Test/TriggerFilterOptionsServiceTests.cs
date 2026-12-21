using Invokable.Configuration;
using Invokable.Filter;
using Invokable.Service;
using Invokable.Storages;
using Invokable.Trigger.Configuration;
using Invokable.Trigger.Service;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Invokable.Trigger.Test;

public class TriggerFilterOptionsServiceTests
{
    [Test]
    public async Task Add_attaches_the_filter_to_the_trigger_and_applies_it()
    {
        var store = new Mock<IJobFeatureStore>();
        var timeProvider = new TestTimeProvider { Now = new DateTimeOffset(2026, 12, 21, 11, 0, 0, TimeSpan.Zero) };
        using var host = CreateHost(store.Object, timeProvider, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job"));

        await host.Services.GetRequiredService<IntervalTriggerService>().CreateAsync("test-job", new IntervalOptions(TimeSpan.FromMinutes(5)));
        await host.Services.GetRequiredService<TimeWindowFilterService>().AddAsync("test-job", new TimeWindowOptions(new TimeOnly(10, 0), new TimeOnly(12, 0)));

        store.Verify(item => item.UpsertForJobAsync(
            "test-job",
            typeof(TriggersFeature).FullName!,
            It.Is<string>(json => json.Contains(typeof(TimeWindowFilter).FullName!)),
            It.IsAny<CancellationToken>()), Times.Once);

        var feature = await host.Services.GetRequiredService<IJobFeatureService>().GetFeatureAsync<TriggersFeature>("test-job");
        var filter = feature!.Triggers.Single().Filters.Single();
        Assert.That(filter.FilterType, Is.EqualTo(typeof(TimeWindowFilter).FullName));
        Assert.That(filter.ConfigJson, Does.Contain("10:00"));

        var filters = host.Services.GetRequiredService<ITriggerFilterService>().Read("test-job", "0");
        Assert.That(filters, Has.Count.EqualTo(1));
        Assert.That(await filters[0].ShouldExecuteAsync(new TriggerContext(null!, null)), Is.True); // 11:00 is inside 10:00–12:00

        var options = await host.Services.GetRequiredService<TimeWindowFilterService>().ReadAsync("test-job");
        Assert.That(options, Is.Not.Null);
        Assert.That(options!.Start, Is.EqualTo(new TimeOnly(10, 0)));
    }

    [Test]
    public async Task Update_and_remove_target_their_filter_occurrence_and_keep_the_other_filters()
    {
        var timeProvider = new TestTimeProvider { Now = new DateTimeOffset(2026, 12, 21, 11, 0, 0, TimeSpan.Zero) };
        using var host = CreateHost(null, timeProvider, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job"));

        await host.Services.GetRequiredService<IntervalTriggerService>().CreateAsync("test-job", new IntervalOptions(TimeSpan.FromMinutes(5)));
        var windowService = host.Services.GetRequiredService<TimeWindowFilterService>();
        var daysService = host.Services.GetRequiredService<DayOfWeekFilterService>();
        await windowService.AddAsync("test-job", new TimeWindowOptions(new TimeOnly(10, 0), new TimeOnly(12, 0)));
        await daysService.AddAsync("test-job", DaysFilterOptions.FromMask(Weekdays.Workdays));

        await windowService.UpdateAsync("test-job", new TimeWindowOptions(new TimeOnly(6, 0), new TimeOnly(8, 0)));

        var feature = await host.Services.GetRequiredService<IJobFeatureService>().GetFeatureAsync<TriggersFeature>("test-job");
        Assert.That(feature!.Triggers.Single().Filters, Has.Count.EqualTo(2));
        Assert.That((await windowService.ReadAsync("test-job"))!.Start, Is.EqualTo(new TimeOnly(6, 0)));
        Assert.That((await daysService.ReadAsync("test-job"))!.Mask, Is.EqualTo(Weekdays.Workdays));

        await windowService.RemoveAsync("test-job");

        feature = await host.Services.GetRequiredService<IJobFeatureService>().GetFeatureAsync<TriggersFeature>("test-job");
        var remaining = feature!.Triggers.Single().Filters.Single();
        Assert.That(remaining.FilterType, Is.EqualTo(typeof(DayOfWeekFilter).FullName));
        Assert.That(host.Services.GetRequiredService<ITriggerFilterService>().Read("test-job", "0"), Has.Count.EqualTo(1));
    }

    [Test]
    public void Add_fails_fast_when_the_job_carries_no_trigger_at_the_position()
    {
        using var host = CreateHost(null, null, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job"));

        var service = host.Services.GetRequiredService<TimeWindowFilterService>();

        Assert.That(async () => await service.AddAsync("test-job", new TimeWindowOptions(new TimeOnly(10, 0), new TimeOnly(12, 0))), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public async Task Read_returns_null_when_the_filter_or_the_trigger_is_absent()
    {
        using var host = CreateHost(null, null, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job"));

        var service = host.Services.GetRequiredService<TimeWindowFilterService>();
        await host.Services.GetRequiredService<IntervalTriggerService>().CreateAsync("test-job", new IntervalOptions(TimeSpan.FromMinutes(5)));

        Assert.That(await service.ReadAsync("test-job"), Is.Null);
        Assert.That(await service.ReadAsync("test-job", triggerIndex: 3), Is.Null);
    }

    private static IHost CreateHost(IJobFeatureStore? store, TestTimeProvider? timeProvider, Action<JobDescriptionCollection>? configureJobs)
    {
        var hostBuilder = Host.CreateApplicationBuilder();

        // The time source must be registered before AddInvokable — the trigger module registers the
        // system source with TryAdd, so a later registration would be ignored.
        if (timeProvider is not null)
        {
            hostBuilder.Services.AddSingleton<TimeProvider>(timeProvider);
        }

        hostBuilder.Services.AddInvokable(configure =>
        {
            configure.ConfigureJobs(jobs => configureJobs?.Invoke(jobs));
            configure.AddTriggers();
            configure.AddStandardTriggerServices();
        });

        if (store is not null)
        {
            hostBuilder.Services.AddSingleton<IJobFeatureStore>(store);
        }

        return hostBuilder.Build();
    }
}
