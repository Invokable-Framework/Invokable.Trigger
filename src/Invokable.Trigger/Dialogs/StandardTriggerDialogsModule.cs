using Invokable.Configuration;
using Invokable.Filter;
using Invokable.Module;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace Invokable.Trigger.Dialogs;

/// <summary>Registers the configuration dialogs of the standard triggers and filters.</summary>
/// <remarks>The standard dialogs name their trigger and filter types, so they live in the Invokable.Trigger package next to them — the abstractions package cannot reference them.</remarks>
public sealed class StandardTriggerDialogsModule : IInvokableModule
{
    /// <inheritdoc />
    public string Name => "Invokable.Trigger.StandardDialogs";

    /// <inheritdoc />
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<ITriggerDialog, IntervalTriggerDialog>();
        services.AddSingleton<ITriggerDialog, DailyTriggerDialog>();
        services.AddSingleton<ITriggerFilterDialog, TimeWindowFilterDialog>();
    }

    /// <inheritdoc />
    public void Configure(IInvokableConfigurationBuilder builder)
    {
    }
}
