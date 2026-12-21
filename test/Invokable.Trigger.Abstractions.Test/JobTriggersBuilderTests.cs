using Invokable.Configuration;
using Invokable.Trigger.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test;

public class JobTriggersBuilderTests
{
    [Test]
    public void A_scope_builds_the_definition_with_its_filters_in_order()
    {
        var triggers = new JobTriggersBuilder();

        triggers.Trigger(scope => scope
            .AddTrigger(typeof(TestTrigger), typeof(TestTriggerOptions), "{}")
            .AddFilter(typeof(TestFilter))
            .AddFilter(typeof(FakeFilter)));

        var definitions = triggers.Build();
        Assert.That(definitions, Has.Count.EqualTo(1));
        Assert.That(definitions[0].TriggerType, Is.EqualTo(typeof(TestTrigger).FullName));
        Assert.That(definitions[0].OptionsType, Is.EqualTo(typeof(TestTriggerOptions).FullName));
        Assert.That(definitions[0].ConfigJson, Is.EqualTo("{}"));
        Assert.That(definitions[0].Filters.Select(filter => filter.FilterType), Is.EqualTo(new[] { typeof(TestFilter).FullName, typeof(FakeFilter).FullName }));
    }

    [Test]
    public void A_scope_rejects_a_second_trigger()
    {
        var triggers = new JobTriggersBuilder();

        var failure = Assert.Throws<InvalidOperationException>(() => triggers.Trigger(scope => scope
            .AddTrigger(typeof(TestTrigger))
            .AddTrigger(typeof(SimpleTrigger))));

        Assert.That(failure!.Message, Does.Contain("already declared"));
    }

    [Test]
    public void A_scope_without_a_trigger_throws()
    {
        var triggers = new JobTriggersBuilder();

        var failure = Assert.Throws<InvalidOperationException>(() => triggers.Trigger(_ => { }));
        Assert.That(failure!.Message, Does.Contain("did not declare"));
    }

    [Test]
    public void Multiple_scopes_build_multiple_definitions()
    {
        var triggers = new JobTriggersBuilder();

        triggers.Trigger(scope => scope.AddTrigger(typeof(TestTrigger)));
        triggers.Trigger(scope => scope.AddTrigger(typeof(SimpleTrigger)));

        var definitions = triggers.Build();
        Assert.That(definitions, Has.Count.EqualTo(2));
        Assert.That(definitions[0].TriggerType, Is.EqualTo(typeof(TestTrigger).FullName));
        Assert.That(definitions[1].TriggerType, Is.EqualTo(typeof(SimpleTrigger).FullName));
    }

    [Test]
    public async Task The_extension_attaches_the_feature_to_the_job_description()
    {
        var hostBuilder = Host.CreateApplicationBuilder();
        hostBuilder.Services.AddInvokable(configure => configure.ConfigureJobs(jobs => jobs
            .Add<TestWorker>(worker => worker.RunAsync)
            .Id("test-job")
            .Triggers(triggers => triggers.Trigger(scope => scope.AddTrigger(typeof(TestTrigger))))));

        using var host = hostBuilder.Build();

        var description = host.Services.GetRequiredService<JobDescriptionCollection>().Read("test-job");
        description.GetFeature<TriggersFeature>(out var feature);

        Assert.That(feature, Is.Not.Null);
        Assert.That(feature!.Triggers, Has.Count.EqualTo(1));
        Assert.That(feature.Triggers[0].TriggerType, Is.EqualTo(typeof(TestTrigger).FullName));
    }
}
