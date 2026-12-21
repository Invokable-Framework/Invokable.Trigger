using Invokable.Configuration;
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

public class TriggerOptionsServiceTests
{
    [Test]
    public async Task Create_registers_the_trigger_persists_it_and_the_read_returns_the_options()
    {
        var store = new Mock<IJobFeatureStore>();
        using var host = CreateHost(store.Object, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job"));

        var service = host.Services.GetRequiredService<IntervalTriggerService>();
        await service.CreateAsync("test-job", new IntervalOptions(TimeSpan.FromMinutes(5)));

        store.Verify(item => item.UpsertForJobAsync(
            "test-job",
            typeof(TriggersFeature).FullName!,
            It.Is<string>(json => json.Contains(typeof(IntervalTrigger).FullName!) && json.Contains("00:05:00")),
            It.IsAny<CancellationToken>()), Times.Once);

        var registrations = host.Services.GetRequiredService<ITriggerService>().Read("test-job");
        Assert.That(registrations, Has.Count.EqualTo(1));
        Assert.That(registrations[0].Trigger, Is.InstanceOf<IntervalTrigger>());

        var options = await service.ReadAsync("test-job");
        Assert.That(options, Is.Not.Null);
        Assert.That(options!.Interval, Is.EqualTo(TimeSpan.FromMinutes(5)));

        var feature = await host.Services.GetRequiredService<IJobFeatureService>().GetFeatureAsync<TriggersFeature>("test-job");
        Assert.That(feature!.Triggers.Single().OptionsType, Is.EqualTo(typeof(IntervalOptions).FullName));
    }

    [Test]
    public async Task The_indexes_address_the_occurrences_of_the_trigger_type_type_scoped()
    {
        using var host = CreateHost(store: null, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job"));

        var intervalService = host.Services.GetRequiredService<IntervalTriggerService>();
        await intervalService.CreateAsync("test-job", new IntervalOptions(TimeSpan.FromMinutes(5)));
        await intervalService.CreateAsync("test-job", new IntervalOptions(TimeSpan.FromMinutes(10)));

        Assert.That((await intervalService.ReadAsync("test-job", index: 0))!.Interval, Is.EqualTo(TimeSpan.FromMinutes(5)));
        Assert.That((await intervalService.ReadAsync("test-job", index: 1))!.Interval, Is.EqualTo(TimeSpan.FromMinutes(10)));

        await intervalService.UpdateAsync("test-job", new IntervalOptions(TimeSpan.FromMinutes(15)), index: 1);
        Assert.That((await intervalService.ReadAsync("test-job", index: 0))!.Interval, Is.EqualTo(TimeSpan.FromMinutes(5)));
        Assert.That((await intervalService.ReadAsync("test-job", index: 1))!.Interval, Is.EqualTo(TimeSpan.FromMinutes(15)));

        await intervalService.RemoveAsync("test-job", index: 0);
        Assert.That((await intervalService.ReadAsync("test-job"))!.Interval, Is.EqualTo(TimeSpan.FromMinutes(15)));
        Assert.That(host.Services.GetRequiredService<ITriggerService>().Read("test-job"), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task The_service_of_one_trigger_type_never_touches_the_triggers_of_another_type()
    {
        using var host = CreateHost(store: null, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job"));

        var intervalService = host.Services.GetRequiredService<IntervalTriggerService>();
        var dailyService = host.Services.GetRequiredService<DailyTriggerService>();
        await intervalService.CreateAsync("test-job", new IntervalOptions(TimeSpan.FromMinutes(5)));
        await dailyService.CreateAsync("test-job", new DailyOptions(new TimeOnly(22, 0)));

        await dailyService.RemoveAsync("test-job");

        var registrations = host.Services.GetRequiredService<ITriggerService>().Read("test-job");
        Assert.That(registrations, Has.Count.EqualTo(1));
        Assert.That(registrations[0].Trigger, Is.InstanceOf<IntervalTrigger>());
        Assert.That((await intervalService.ReadAsync("test-job"))!.Interval, Is.EqualTo(TimeSpan.FromMinutes(5)));
    }

    [Test]
    public async Task Remove_clears_the_registrations_of_the_job()
    {
        using var host = CreateHost(store: null, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job"));

        var service = host.Services.GetRequiredService<IntervalTriggerService>();
        await service.CreateAsync("test-job", new IntervalOptions(TimeSpan.FromMinutes(5)));
        await service.RemoveAsync("test-job");

        Assert.That(host.Services.GetRequiredService<ITriggerService>().Read("test-job"), Is.Empty);
        Assert.That(await service.ReadAsync("test-job"), Is.Null);
    }

    [Test]
    public void Update_and_remove_fail_fast_for_unknown_occurrences()
    {
        using var host = CreateHost(store: null, configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job"));

        var service = host.Services.GetRequiredService<IntervalTriggerService>();

        Assert.That(async () => await service.UpdateAsync("test-job", new IntervalOptions(TimeSpan.FromMinutes(5))), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(async () => await service.RemoveAsync("test-job"), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    private static IHost CreateHost(IJobFeatureStore? store, Action<JobDescriptionCollection>? configureJobs)
    {
        var hostBuilder = Host.CreateApplicationBuilder();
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
