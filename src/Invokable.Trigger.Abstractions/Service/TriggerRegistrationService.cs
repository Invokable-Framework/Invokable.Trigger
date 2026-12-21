using Invokable.Configuration;
using Invokable.Filter;
using Invokable.Storages;
using Invokable.Trigger.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger.Service;

/// <summary>Applies a trigger feature to the runtime registries of one job and commits it to the durable state; shared by the module (startup), the triggers dialog, and the trigger options services.</summary>
public sealed class TriggerRegistrationService
{
    private readonly IServiceProvider serviceProvider;
    private readonly IJobFeatureStore? featureStore;
    private readonly ILogger<TriggerRegistrationService> logger;

    /// <summary>Creates the registration service.</summary>
    /// <param name="serviceProvider">The application service provider the trigger instances are created through.</param>
    /// <param name="featureStore">The store the trigger feature is persisted in, or <see langword="null"/> when no storage is configured.</param>
    /// <param name="logger">An optional logger.</param>
    public TriggerRegistrationService(IServiceProvider serviceProvider, IJobFeatureStore? featureStore = null, ILogger<TriggerRegistrationService>? logger = null)
    {
        this.serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        this.featureStore = featureStore;
        this.logger = logger ?? NullLogger<TriggerRegistrationService>.Instance;
    }

    /// <summary>Replaces the trigger registrations of a job with the supplied feature.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="feature">The trigger feature to apply, or <see langword="null"/> to clear the registrations.</param>
    public void Apply(string jobId, TriggersFeature? feature)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        var triggerService = serviceProvider.GetRequiredService<ITriggerService>();
        var filterService = serviceProvider.GetRequiredService<ITriggerFilterService>();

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
            triggerService.Register(jobId, triggerKey, TriggerFactory.CreateTrigger(serviceProvider, definition));
            filterService.Register(jobId, triggerKey, definition.Filters.Select(filter => TriggerFactory.CreateFilter(serviceProvider, filter)).ToArray());
            key++;
        }
    }

    /// <summary>Commits the trigger feature of a job: updates the in-memory description (the same place the startup restore writes to), persists the feature in the store, and applies the registrations.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="feature">The trigger feature to commit, or <see langword="null"/> to clear the configuration.</param>
    /// <param name="cancellationToken">The token that cancels the commit.</param>
    public async Task CommitAsync(string jobId, TriggersFeature? feature, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        foreach (var collection in serviceProvider.GetServices<JobDescriptionCollection>())
        {
            var description = collection.Find(jobId);
            if (description is not null)
            {
                description.Features[typeof(TriggersFeature)] = feature;
            }
        }

        if (featureStore is not null && feature is not null)
        {
            try
            {
                await featureStore.UpsertForJobAsync(jobId, typeof(TriggersFeature).FullName!, JsonSerializer.Serialize(feature, TriggerJsonOptions.SerializerOptions), cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Persisting the trigger feature of the job {JobId} failed; the registrations are applied for this run only.", jobId);
            }
        }

        Apply(jobId, feature);
    }
}
