using Invokable.Configuration;
using Invokable.Filter;
using Invokable.Module;
using Invokable.Observability;
using Invokable.Trigger;
using Invokable.Trigger.Dialogs;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace Invokable.Trigger.Dialogs;

/// <summary>Registers the configuration dialogs of the standard triggers and filters.</summary>
/// <remarks>The standard dialogs name their trigger and filter types, so they live in the Invokable.Trigger package next to them — the abstractions package cannot reference them. The module opts in to the module auto-discovery, so <c>AddStandardTriggerDialogs</c> is optional.</remarks>
[InvokableModuleAutoDiscoverOptIn]
public sealed class StandardTriggerDialogsModule : IInvokableModule
{
    /// <inheritdoc />
    public string Name => "Invokable.Trigger.StandardDialogs";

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
