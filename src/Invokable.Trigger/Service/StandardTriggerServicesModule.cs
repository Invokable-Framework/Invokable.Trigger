using Invokable.Configuration;
using Invokable.TriggerFilter;
using Invokable.Configuration.Module;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace Invokable.Service;

/// <summary>Registers the targeted services of the standard triggers and filters; the programmatic counterpart to the configuration dialogs.</summary>
/// <remarks>The services name their trigger and filter types, so they live in the Invokable.Trigger package next to them — the abstractions package cannot reference them. They require <c>AddTriggers</c> for the registration service and <c>AddInvokable</c> for the job feature service — with the module auto-discovery the trigger module loads alongside. The module opts in to the module auto-discovery, so <c>AddStandardTriggerServices</c> is optional.</remarks>
[InvokableModuleAutoDiscoverOptIn]
public sealed class StandardTriggerServicesModule : IInvokableModule
{
    /// <inheritdoc />
    public string Name => "Invokable.Trigger.StandardServices";

    /// <inheritdoc />
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IntervalTriggerService>();
        services.AddSingleton<DailyTriggerService>();
        services.AddSingleton<WeeklyTriggerService>();
        services.AddSingleton<AtTriggerService>();
        services.AddSingleton<AfterTriggerService>();
        services.AddSingleton<OnFailureTriggerService>();
        services.AddSingleton<FileTriggerService>();
        services.AddSingleton<EventTriggerService>();
        services.AddSingleton<JobEventTriggerService>();
        services.AddSingleton<TimeWindowFilterService>();
        services.AddSingleton<DayOfWeekFilterService>();
        services.AddSingleton<MaxExecutionsFilterService>();
    }

    /// <inheritdoc />
    public void Configure(IInvokableConfigurationBuilder builder)
    {
    }
}
