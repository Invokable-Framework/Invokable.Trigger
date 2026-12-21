using Invokable.Trigger.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test;

public class TriggerFactoryTests
{
    [Test]
    public async Task Creates_a_trigger_with_injected_options()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var definition = new TriggerDefinition(typeof(TestTrigger).FullName!, typeof(TestTriggerOptions).FullName!, """{"value":7}""", Array.Empty<TriggerFilterDefinition>());

        var trigger = TriggerFactory.CreateTrigger(provider, definition);

        Assert.That(trigger, Is.InstanceOf<TestTrigger>());
        Assert.That(((TestTrigger)trigger).Options.Value, Is.EqualTo(7));
    }

    [Test]
    public void Creates_a_trigger_without_options()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var definition = new TriggerDefinition(typeof(SimpleTrigger).FullName!, null, null, Array.Empty<TriggerFilterDefinition>());

        var trigger = TriggerFactory.CreateTrigger(provider, definition);

        Assert.That(trigger, Is.InstanceOf<SimpleTrigger>());
    }

    [Test]
    public void An_unknown_trigger_type_throws()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var definition = new TriggerDefinition("No.Such.TriggerType", null, null, Array.Empty<TriggerFilterDefinition>());

        var failure = Assert.Throws<InvalidOperationException>(() => TriggerFactory.CreateTrigger(provider, definition));
        Assert.That(failure!.Message, Does.Contain("No.Such.TriggerType"));
    }

    [Test]
    public void A_type_not_implementing_the_contract_throws()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var definition = new TriggerDefinition(typeof(object).FullName!, null, null, Array.Empty<TriggerFilterDefinition>());

        var failure = Assert.Throws<InvalidOperationException>(() => TriggerFactory.CreateTrigger(provider, definition));
        Assert.That(failure!.Message, Does.Contain(nameof(ITrigger)));
    }

    [Test]
    public void An_unreadable_configuration_throws()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var definition = new TriggerDefinition(typeof(TestTrigger).FullName!, typeof(TestTriggerOptions).FullName!, "not json", Array.Empty<TriggerFilterDefinition>());

        Assert.Throws<InvalidOperationException>(() => TriggerFactory.CreateTrigger(provider, definition));
    }

    [Test]
    public async Task Creates_a_filter_with_injected_options()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var definition = new TriggerFilterDefinition(typeof(TestFilter).FullName!, typeof(TestFilterOptions).FullName!, """{"name":"hq"}""");

        var filter = TriggerFactory.CreateFilter(provider, definition);

        Assert.That(filter, Is.InstanceOf<TestFilter>());
        Assert.That(((TestFilter)filter).Options.Name, Is.EqualTo("hq"));
    }
}
