using Invokable.Configuration;
using Invokable.Module;
using Invokable.Service;
using Invokable.Trigger.Configuration;
using Invokable.Trigger.Service;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System;
using System.Globalization;
using System.Linq;

namespace Invokable.Trigger;

/// <summary>Registers the trigger engine and its services, and materializes the trigger configuration of every job into runtime registrations.</summary>
/// <remarks>The materialization runs in the <c>ConfigureJob</c> callback — after the persisted feature state was restored, so the database wins over the code. The registration is idempotent: a job that no longer declares triggers loses its registrations. The module also registers the system <see cref="TimeProvider"/> unless the host supplies its own — the triggers resolve their time through it.</remarks>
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
        services.TryAddSingleton<TriggerEngine>();
        services.AddHostedService(serviceProvider => serviceProvider.GetRequiredService<TriggerEngine>());
    }

    /// <inheritdoc />
    public void Configure(IInvokableConfigurationBuilder builder)
    {
    }

    /// <inheritdoc />
    /// <remarks>Reads the trigger feature of the job and (re)registers the trigger instances with their filters. A job without the feature loses its registrations.</remarks>
    public void ConfigureJob(IServiceProvider serviceProvider, IJob job)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(job);

        var triggerService = serviceProvider.GetRequiredService<ITriggerService>();
        var filterService = serviceProvider.GetRequiredService<ITriggerFilterService>();
        var featureService = serviceProvider.GetService<IJobFeatureService>();

        var feature = featureService?.GetFeatureAsync<TriggersFeature>(job.Id).GetAwaiter().GetResult();
        if (feature is null || feature.Triggers.Count == 0)
        {
            triggerService.Remove(job.Id);
            filterService.Remove(job.Id);
            return;
        }

        // The registration replaces the whole previous set, so a changed configuration cannot leave stale keys behind.
        triggerService.Remove(job.Id);
        filterService.Remove(job.Id);

        var key = 0;
        foreach (var definition in feature.Triggers)
        {
            var triggerKey = key.ToString(CultureInfo.InvariantCulture);
            triggerService.Register(job.Id, triggerKey, TriggerFactory.CreateTrigger(serviceProvider, definition));
            filterService.Register(job.Id, triggerKey, definition.Filters.Select(filter => TriggerFactory.CreateFilter(serviceProvider, filter)).ToArray());
            key++;
        }
    }
}
