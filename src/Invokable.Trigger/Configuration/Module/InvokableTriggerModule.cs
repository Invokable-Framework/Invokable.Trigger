using Invokable.Configuration.Module;
using Invokable.Observability;
using Microsoft.Extensions.DependencyInjection;
using System;
using Invokable.TriggerFilter;
using Invokable.Configuration.Dialogs;

namespace Invokable.Configuration.Module;

/// <summary>Registers the configuration dialogs of the standard triggers and filters.</summary>
/// <remarks>The standard dialogs name their trigger and filter types, so they live in the Invokable.Trigger package next to them — the abstractions package cannot reference them. The module opts in to the module auto-discovery, so <c>AddStandardTriggerDialogs</c> is optional.</remarks>
[InvokableModuleAutoDiscoverOptIn]
public sealed class InvokableTriggerModule : IInvokableModule
{
    /// <inheritdoc />
    public string Name => "Invokable.Trigger.Standard";

    /// <inheritdoc />
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<ITriggerDialog, IntervalTriggerDialog>();
        services.AddSingleton<ITriggerDialog, DailyTriggerDialog>();
        services.AddSingleton<ITriggerDialog, WeeklyTriggerDialog>();
        services.AddSingleton<ITriggerDialog, AtTriggerDialog>();
        services.AddSingleton<ITriggerDialog, AfterTriggerDialog>();
        services.AddSingleton<ITriggerDialog, OnFailureDialog>();
        services.AddSingleton<ITriggerDialog, FileTriggerDialog>();
        services.AddSingleton<ITriggerDialog, EventTriggerDialog>();
        services.AddSingleton<ITriggerDialog, JobEventTriggerDialog>();
        services.AddSingleton<ITriggerFilterDialog, TimeWindowFilterDialog>();
        services.AddSingleton<ITriggerFilterDialog, DayOfWeekFilterDialog>();
        services.AddSingleton<ITriggerFilterDialog, MaxExecutionsFilterDialog>();
    }

    /// <inheritdoc />
    public void Configure(IInvokableConfigurationBuilder builder)
    {
    }
}
