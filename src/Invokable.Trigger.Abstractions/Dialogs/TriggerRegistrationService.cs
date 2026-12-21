using Invokable.Filter;
using Invokable.Trigger.Configuration;
using Invokable.Trigger.Service;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Globalization;
using System.Linq;

namespace Invokable.Trigger.Dialogs;

/// <summary>Applies a trigger feature to the runtime registries of one job; shared by the module (startup) and the triggers dialog (runtime changes).</summary>
public sealed class TriggerRegistrationService
{
    /// <summary>Replaces the trigger registrations of a job with the supplied feature.</summary>
    /// <param name="services">The service provider the trigger instances are created through.</param>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="feature">The trigger feature to apply, or <see langword="null"/> to clear the registrations.</param>
    public void Apply(IServiceProvider services, string jobId, TriggersFeature? feature)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        var triggerService = services.GetRequiredService<ITriggerService>();
        var filterService = services.GetRequiredService<ITriggerFilterService>();

        // The registration replaces the whole previous set, so a changed configuration cannot leave stale keys behind.
        triggerService.Remove(jobId);
        filterService.Remove(jobId);

        if (feature is null || feature.Triggers.Count == 0)
        {
            return;
        }

        var key = 0;
        foreach (var definition in feature.Triggers)
        {
            var triggerKey = key.ToString(CultureInfo.InvariantCulture);
            triggerService.Register(jobId, triggerKey, TriggerFactory.CreateTrigger(services, definition));
            filterService.Register(jobId, triggerKey, definition.Filters.Select(filter => TriggerFactory.CreateFilter(services, filter)).ToArray());
            key++;
        }
    }
}
