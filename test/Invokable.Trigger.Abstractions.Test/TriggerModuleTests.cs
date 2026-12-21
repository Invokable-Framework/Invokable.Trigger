using Invokable.Configuration;
using Invokable.Exceptions;
using Invokable.Module;
using Invokable.Service;
using Invokable.Trigger.Configuration;
using Invokable.Filter;
using Invokable.Trigger.Service;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test;

public class TriggerModuleTests
{
    [Test]
    public async Task AddTriggers_registers_the_services_and_the_engine()
    {
        using var host = CreateHost(configureJobs: jobs => jobs.Add<TestWorker>(worker => worker.RunAsync).Id("test-job"));

        var triggerService = host.Services.GetRequiredService<ITriggerService>();
        Assert.That(host.Services.GetRequiredService<ITriggerFilterService>(), Is.Not.Null);
        var first = host.Services.GetRequiredService<TriggerEngine>();
        var second = host.Services.GetRequiredService<TriggerEngine>();
        Assert.That(second, Is.SameAs(first));
        Assert.That(host.Services.GetServices<IHostedService>().Any(), Is.True);
        Assert.That(triggerService.ReadAll(), Is.Empty);
    }

    [Test]
    public async Task ConfigureJob_registers_the_triggers_and_filters_of_the_feature()
    {
        using var host = CreateHost(configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job")
            .Trigger(scope => scope
                .AddTrigger(typeof(TestTrigger), typeof(TestTriggerOptions), """{"value":42}""")
                .AddFilter(typeof(TestFilter), typeof(TestFilterOptions), """{"name":"hq"}""")));

        var module = ResolveModule(host);
        module.ConfigureJob(host.Services, host.Services.GetRequiredService<IJobService>().Find("test-job")!);

        var triggerService = host.Services.GetRequiredService<ITriggerService>();
        var registrations = triggerService.Read("test-job");
        Assert.That(registrations, Has.Count.EqualTo(1));
        Assert.That(registrations[0].Key, Is.EqualTo("0"));
        Assert.That(registrations[0].Trigger, Is.InstanceOf<TestTrigger>());
        Assert.That(((TestTrigger)registrations[0].Trigger).Options.Value, Is.EqualTo(42));

        var filterService = host.Services.GetRequiredService<ITriggerFilterService>();
        var filters = filterService.Read("test-job", "0");
        Assert.That(filters, Has.Count.EqualTo(1));
        Assert.That(((TestFilter)filters[0]).Options.Name, Is.EqualTo("hq"));
    }

    [Test]
    public async Task ConfigureJob_replaces_a_changed_configuration_without_stale_keys()
    {
        using var host = CreateHost(configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job")
            .Trigger(scope => scope.AddTrigger(typeof(SimpleTrigger)))
            .Trigger(scope => scope.AddTrigger(typeof(TestTrigger), typeof(TestTriggerOptions), """{"value":42}""")));

        var module = ResolveModule(host);
        var job = host.Services.GetRequiredService<IJobService>().Find("test-job")!;
        module.ConfigureJob(host.Services, job);
        Assert.That(host.Services.GetRequiredService<ITriggerService>().Read("test-job"), Has.Count.EqualTo(2));

        // The code configuration changes to a single trigger; the module replaces the whole set.
        var description = host.Services.GetRequiredService<JobDescriptionCollection>().Read("test-job");
        description.GetFeature<TriggersFeature>(out var feature);
        description.Features[typeof(TriggersFeature)] = new TriggersFeature(feature!.Triggers.Take(1).ToArray());

        module.ConfigureJob(host.Services, job);

        var registrations = host.Services.GetRequiredService<ITriggerService>().Read("test-job");
        Assert.That(registrations, Has.Count.EqualTo(1));
        Assert.That(registrations[0].Key, Is.EqualTo("0"));
        Assert.That(host.Services.GetRequiredService<ITriggerFilterService>().Read("test-job", "1"), Is.Empty);
    }

    [Test]
    public async Task ConfigureJob_clears_the_registrations_of_a_job_without_triggers()
    {
        using var host = CreateHost(configureJobs: jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job")
            .Trigger(scope => scope.AddTrigger(typeof(SimpleTrigger))));

        var module = ResolveModule(host);
        var job = host.Services.GetRequiredService<IJobService>().Find("test-job")!;
        module.ConfigureJob(host.Services, job);
        Assert.That(host.Services.GetRequiredService<ITriggerService>().Read("test-job"), Has.Count.EqualTo(1));

        var description = host.Services.GetRequiredService<JobDescriptionCollection>().Read("test-job");
        description.GetFeature<TriggersFeature>(out var feature);
        description.Features[typeof(TriggersFeature)] = new TriggersFeature(Array.Empty<TriggerDefinition>());

        module.ConfigureJob(host.Services, job);

        Assert.That(host.Services.GetRequiredService<ITriggerService>().Read("test-job"), Is.Empty);
        Assert.That(host.Services.GetRequiredService<ITriggerFilterService>().Read("test-job", "0"), Is.Empty);
    }

    [Test]
    public async Task The_trigger_configuration_loads_without_AddTriggers_through_the_discovery()
    {
        var hostBuilder = Host.CreateApplicationBuilder();
        hostBuilder.Services.AddInvokable(configure => configure.ConfigureJobs(jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job")
            .Trigger(scope => scope.AddTrigger(typeof(TestTrigger)))));

        using var host = hostBuilder.Build();

        // The trigger module opts in to the module auto-discovery, so the engine services exist without AddTriggers.
        Assert.That(host.Services.GetRequiredService<ITriggerService>(), Is.Not.Null);
    }

    [Test]
    public async Task AddTriggers_twice_applies_the_module_exactly_once()
    {
        var hostBuilder = Host.CreateApplicationBuilder();
        hostBuilder.Services.AddInvokable(configure =>
        {
            configure.AddTriggers();
            configure.AddTriggers();
        });

        using var host = hostBuilder.Build();

        // A module type is applied at most once; the repeated registration is ignored instead of failing at startup.
        Assert.That(host.Services.GetRequiredService<IInvokableModuleManager>().Modules.OfType<TriggerModule>().Count(), Is.EqualTo(1));
    }

    private static TriggerModule ResolveModule(IHost host)
    {
        return host.Services.GetRequiredService<IInvokableModuleManager>().Modules.OfType<TriggerModule>().Single();
    }

    private static IHost CreateHost(Action<JobDescriptionCollection>? configureJobs = null)
    {
        var hostBuilder = Host.CreateApplicationBuilder();
        hostBuilder.Services.AddInvokable(configure =>
        {
            configure.ConfigureJobs(jobs => configureJobs?.Invoke(jobs));
            configure.AddTriggers();
        });
        return hostBuilder.Build();
    }
}
