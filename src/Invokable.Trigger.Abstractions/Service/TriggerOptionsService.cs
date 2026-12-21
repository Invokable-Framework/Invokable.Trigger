using Invokable.Configuration;
using Invokable.Filter;
using Invokable.Service;
using Invokable.Trigger.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger.Service;

/// <summary>The targeted developer service of one trigger type: reads, creates, updates, and removes its configuration on jobs; every change commits like a dialog save — the description, the store, and the runtime registrations.</summary>
/// <remarks>
/// The addressing is type-scoped: the index selects the n-th occurrence of this trigger type on the job, not the n-th trigger of the job,
/// so a service never touches the triggers of another type. A job may carry several occurrences of the same trigger type.
/// </remarks>
/// <typeparam name="TTrigger">The trigger type the service targets.</typeparam>
/// <typeparam name="TOptions">The options type of the trigger.</typeparam>
public abstract class TriggerOptionsService<TTrigger, TOptions>
    where TTrigger : ITrigger
    where TOptions : class
{
    private readonly TriggerRegistrationService registrationService;
    private readonly IJobFeatureService featureService;

    /// <summary>Creates the options service.</summary>
    /// <param name="registrationService">Commits the changed trigger feature of the job.</param>
    /// <param name="featureService">Reads the current trigger feature of the job.</param>
    protected TriggerOptionsService(TriggerRegistrationService registrationService, IJobFeatureService featureService)
    {
        this.registrationService = registrationService ?? throw new ArgumentNullException(nameof(registrationService));
        this.featureService = featureService ?? throw new ArgumentNullException(nameof(featureService));
    }

    /// <summary>Reads the options of the occurrence at the index; <see langword="null"/> when the job carries no such trigger or it holds no configuration.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="index">The occurrence of this trigger type on the job, starting at 0.</param>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    public async Task<TOptions?> ReadAsync(string jobId, int index = 0, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        var definition = FindDefinition(await ReadFeatureAsync(jobId, cancellationToken), index);
        return definition?.ConfigJson is null ? null : DeserializeOptions(definition.ConfigJson);
    }

    /// <summary>Appends a new trigger of this type with the options and optional filters to the job.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="options">The options of the new trigger.</param>
    /// <param name="filters">The filter definitions attached to the new trigger, or <see langword="null"/> for none.</param>
    /// <param name="cancellationToken">The token that cancels the commit.</param>
    public Task CreateAsync(string jobId, TOptions options, IReadOnlyList<TriggerFilterDefinition>? filters = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);
        ArgumentNullException.ThrowIfNull(options);

        return CommitAsync(jobId, feature => feature.Triggers.Append(CreateDefinition(options, filters)).ToList(), cancellationToken);
    }

    /// <summary>Replaces the options of the occurrence at the index; its filters are kept.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="options">The new options of the trigger.</param>
    /// <param name="index">The occurrence of this trigger type on the job, starting at 0.</param>
    /// <param name="cancellationToken">The token that cancels the commit.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the job carries no such trigger at the index.</exception>
    public Task UpdateAsync(string jobId, TOptions options, int index = 0, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);
        ArgumentNullException.ThrowIfNull(options);

        return CommitAsync(jobId, feature =>
        {
            var position = PositionOf(feature, index);
            var triggers = feature.Triggers.ToList();
            triggers[position] = CreateDefinition(options, triggers[position].Filters);
            return triggers;
        }, cancellationToken);
    }

    /// <summary>Removes the occurrence at the index.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="index">The occurrence of this trigger type on the job, starting at 0.</param>
    /// <param name="cancellationToken">The token that cancels the commit.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the job carries no such trigger at the index.</exception>
    public Task RemoveAsync(string jobId, int index = 0, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        return CommitAsync(jobId, feature =>
        {
            var position = PositionOf(feature, index);
            var triggers = feature.Triggers.ToList();
            triggers.RemoveAt(position);
            return triggers;
        }, cancellationToken);
    }

    /// <summary>Serializes the options of the trigger; overridden when the options need a custom persisted form.</summary>
    protected virtual string SerializeOptions(TOptions options)
    {
        return JsonSerializer.Serialize(options, TriggerJsonOptions.SerializerOptions);
    }

    /// <summary>Deserializes the persisted options of the trigger; overridden when the options need a custom persisted form.</summary>
    protected virtual TOptions DeserializeOptions(string configJson)
    {
        return JsonSerializer.Deserialize<TOptions>(configJson, TriggerJsonOptions.SerializerOptions)
            ?? throw new InvalidOperationException($"The configuration of '{typeof(TTrigger).FullName}' could not be read as '{typeof(TOptions).FullName}'.");
    }

    private TriggerDefinition CreateDefinition(TOptions options, IReadOnlyList<TriggerFilterDefinition>? filters)
    {
        return new TriggerDefinition(
            typeof(TTrigger).FullName!,
            typeof(TOptions).FullName,
            SerializeOptions(options),
            filters ?? Array.Empty<TriggerFilterDefinition>());
    }

    private async Task CommitAsync(string jobId, Func<TriggersFeature, IReadOnlyList<TriggerDefinition>> change, CancellationToken cancellationToken)
    {
        var feature = await ReadFeatureAsync(jobId, cancellationToken);
        await registrationService.CommitAsync(jobId, new TriggersFeature(change(feature)), cancellationToken);
    }

    private async Task<TriggersFeature> ReadFeatureAsync(string jobId, CancellationToken cancellationToken)
    {
        return await featureService.GetFeatureAsync<TriggersFeature>(jobId, cancellationToken) ?? new TriggersFeature(Array.Empty<TriggerDefinition>());
    }

    private TriggerDefinition? FindDefinition(TriggersFeature feature, int index)
    {
        return feature.Triggers.Where(definition => Matches(definition)).ElementAtOrDefault(index);
    }

    private int PositionOf(TriggersFeature feature, int index)
    {
        var candidates = feature.Triggers.Select((definition, candidate) => (definition, candidate))
            .Where(pair => Matches(pair.definition))
            .Select(pair => pair.candidate)
            .ToList();

        return index >= 0 && index < candidates.Count
            ? candidates[index]
            : throw new ArgumentOutOfRangeException(nameof(index), index, $"The job carries no {typeof(TTrigger).Name} at occurrence {index}.");
    }

    private static bool Matches(TriggerDefinition definition)
    {
        return string.Equals(definition.TriggerType, typeof(TTrigger).FullName, StringComparison.Ordinal);
    }
}
