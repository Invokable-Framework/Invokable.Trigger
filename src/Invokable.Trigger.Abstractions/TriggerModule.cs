using Invokable.Configuration;
using Invokable.Filter;
using Invokable.Module;
using Invokable.Observability;
using Invokable.Service;
using Invokable.Trigger.Configuration;
using Invokable.Trigger.Dialogs;
using Invokable.Trigger.Service;
using Invokable.WebService.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System;
using System.Linq;

namespace Invokable.Trigger;

/// <summary>Registers the trigger engine and its services, and materializes the trigger configuration of every job into runtime registrations.</summary>
/// <remarks>The materialization runs in the <c>ConfigureJob</c> callback — after the persisted feature state was restored, so the database wins over the code. The registration is idempotent: a job that no longer declares triggers loses its registrations. The module also registers the system <see cref="TimeProvider"/> unless the host supplies its own — the triggers resolve their time through it. The module opts in to the module auto-discovery, so <c>AddTriggers</c> is optional.</remarks>
[InvokableModuleAutoDiscoverOptIn]
public sealed class TriggerModule : IInvokableModule
{
    /// <inheritdoc />
    public string Name => "Invokable.Trigger";

    /// <summary>Gets the options of the trigger engine; the <c>AddTriggers</c> configuration configures them.</summary>
    public TriggerOptions Options { get; } = new();

    /// <inheritdoc />
    public void ConfigureServices(IServiceCollection services)
    {
        services.TryAddSingleton(Options);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ITriggerService, TriggerService>();
        services.TryAddSingleton<ITriggerFilterService, TriggerFilterService>();
        services.TryAddSingleton<TriggerRegistrationService>();
        services.TryAddSingleton<TriggerSignalService>();
        services.TryAddSingleton<TriggerEngine>();
        services.AddHostedService(serviceProvider => serviceProvider.GetRequiredService<TriggerEngine>());

        // The all-events bridge feeds every Invokable event into the signal service. The handler lookup
        // resolves the exact service type, so the bridge is registered as an open generic: the container
        // constructs one bridge per published event type — built-in and own domain events alike.
        services.AddSingleton(typeof(IInvokableEventHandler<>), typeof(EventSignalHandler<>));
        services.AddSingleton(new InvokableEventHandlerDescriptor(typeof(IInvokableEvent), typeof(EventSignalHandler<>)));

        // The triggers dialog edits the trigger configuration in the dashboard; the provider contributes it to the dialog catalog.
        // Add — not TryAdd: several providers contribute their dialogs to the catalog (the dashboard registers its own as well).
        services.TryAddSingleton<TriggersDialog>();
        services.AddSingleton<IDialogProvider, TriggerDialogsProvider>();
    }

    /// <inheritdoc />
    public void Configure(IInvokableConfigurationBuilder builder)
    {
    }

    /// <inheritdoc />
    /// <remarks>Reads the trigger feature of the job and applies it to the runtime registries through the shared registration service. A job without the feature loses its registrations.</remarks>
    public void ConfigureJob(IServiceProvider serviceProvider, IJob job)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(job);

        var featureService = serviceProvider.GetService<IJobFeatureService>();
        var feature = featureService?.GetFeatureAsync<TriggersFeature>(job.Id).GetAwaiter().GetResult();

        serviceProvider.GetRequiredService<TriggerRegistrationService>().Apply(job.Id, feature);
    }
}
