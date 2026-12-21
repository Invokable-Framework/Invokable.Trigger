using Invokable.Filter;
using Invokable.Trigger;
using Invokable.Trigger.Configuration;
using Invokable.Trigger.Dialogs;
using Invokable.Trigger.Service;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Linq;

namespace Invokable.Trigger.Test;

public class ModuleDiscoveryTests
{
    [Test]
    public void AddInvokable_alone_loads_the_trigger_modules_through_the_discovery()
    {
        var hostBuilder = Host.CreateApplicationBuilder();
        hostBuilder.Services.AddInvokable();
        using var host = hostBuilder.Build();

        Assert.That(host.Services.GetRequiredService<TriggerEngine>(), Is.Not.Null);
        Assert.That(host.Services.GetRequiredService<TriggerRegistrationService>(), Is.Not.Null);
        Assert.That(host.Services.GetRequiredService<TriggerSignalService>(), Is.Not.Null);
        Assert.That(host.Services.GetRequiredService<IntervalTriggerService>(), Is.Not.Null);
        Assert.That(host.Services.GetRequiredService<TimeWindowFilterService>(), Is.Not.Null);
        Assert.That(host.Services.GetServices<ITriggerDialog>().Select(dialog => dialog.TriggerType), Is.EquivalentTo(new[]
        {
            typeof(IntervalTrigger), typeof(DailyTrigger), typeof(WeeklyTrigger), typeof(AtTrigger), typeof(AfterTrigger),
            typeof(OnFailureTrigger), typeof(FileTrigger), typeof(EventTrigger), typeof(JobEventTrigger)
        }));
        Assert.That(host.Services.GetServices<ITriggerFilterDialog>().Select(dialog => dialog.FilterType), Is.EquivalentTo(new[]
        {
            typeof(TimeWindowFilter), typeof(DayOfWeekFilter), typeof(MaxExecutionsFilter)
        }));
    }

    [Test]
    public void The_explicit_registrations_and_the_discovery_do_not_duplicate_the_modules()
    {
        var hostBuilder = Host.CreateApplicationBuilder();
        hostBuilder.Services.AddInvokable(configure =>
        {
            configure.AddTriggers();
            configure.AddStandardTriggerDialogs();
        });
        using var host = hostBuilder.Build();

        Assert.That(host.Services.GetServices<ITriggerDialog>().Count(), Is.EqualTo(9));
        Assert.That(host.Services.GetServices<ITriggerFilterDialog>().Count(), Is.EqualTo(3));
        Assert.That(host.Services.GetRequiredService<TriggerEngine>(), Is.Not.Null);
    }
}
