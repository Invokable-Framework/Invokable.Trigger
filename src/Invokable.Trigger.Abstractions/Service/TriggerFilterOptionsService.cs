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

/// <summary>The targeted developer service of one filter type: reads, adds, updates, and removes its configuration on the triggers of jobs; every change commits like a dialog save — the description, the store, and the runtime registrations.</summary>
/// <remarks>
/// The filter attaches to one trigger of the job: the <c>triggerIndex</c> selects the trigger at its position in declaration order,
/// the <c>filterIndex</c> selects the n-th filter of this filter type on that trigger. A job without a trigger at the position fails fast.
/// </remarks>
/// <typeparam name="TFilter">The filter type the service targets.</typeparam>
/// <typeparam name="TOptions">The options type of the filter.</typeparam>
public abstract class TriggerFilterOptionsService<TFilter, TOptions>
    where TFilter : ITriggerFilter
    where TOptions : class
{
    private readonly TriggerRegistrationService registrationService;
    private readonly IJobFeatureService featureService;

    /// <summary>Creates the options service.</summary>
    /// <param name="registrationService">Commits the changed trigger feature of the job.</param>
    /// <param name="featureService">Reads the current trigger feature of the job.</param>
    protected TriggerFilterOptionsService(TriggerRegistrationService registrationService, IJobFeatureService featureService)
    {
        this.registrationService = registrationService ?? throw new ArgumentNullException(nameof(registrationService));
        this.featureService = featureService ?? throw new ArgumentNullException(nameof(featureService));
    }

    /// <summary>Reads the options of the filter occurrence; <see langword="null"/> when the trigger carries no filter of this type at the index.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="triggerIndex">The position of the trigger in declaration order, starting at 0.</param>
    /// <param name="filterIndex">The occurrence of this filter type on the trigger, starting at 0.</param>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    public async Task<TOptions?> ReadAsync(string jobId, int triggerIndex = 0, int filterIndex = 0, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        var feature = await ReadFeatureAsync(jobId, cancellationToken);
        if (triggerIndex < 0 || triggerIndex >= feature.Triggers.Count)
        {
            return null;
        }

        var configJson = OccurrencesOf(feature.Triggers[triggerIndex]).ElementAtOrDefault(filterIndex)?.ConfigJson;
        return configJson is null ? null : DeserializeOptions(configJson);
    }

    /// <summary>Appends the filter with the options to the trigger at the position.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="options">The options of the new filter.</param>
    /// <param name="triggerIndex">The position of the trigger in declaration order, starting at 0.</param>
    /// <param name="cancellationToken">The token that cancels the commit.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the job carries no trigger at the position.</exception>
    public Task AddAsync(string jobId, TOptions options, int triggerIndex = 0, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);
        ArgumentNullException.ThrowIfNull(options);

        return CommitAsync(jobId, feature =>
        {
            var trigger = TriggerAt(feature, triggerIndex);
            var filters = trigger.Filters.Append(CreateDefinition(options)).ToList();
            return ReplaceTrigger(feature, triggerIndex, trigger with { Filters = filters });
        }, cancellationToken);
    }

    /// <summary>Replaces the options of the filter occurrence at the indexes.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="options">The new options of the filter.</param>
    /// <param name="triggerIndex">The position of the trigger in declaration order, starting at 0.</param>
    /// <param name="filterIndex">The occurrence of this filter type on the trigger, starting at 0.</param>
    /// <param name="cancellationToken">The token that cancels the commit.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the job carries no trigger at the position or no filter of this type at the index.</exception>
    public Task UpdateAsync(string jobId, TOptions options, int triggerIndex = 0, int filterIndex = 0, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);
        ArgumentNullException.ThrowIfNull(options);

        return CommitAsync(jobId, feature =>
        {
            var trigger = TriggerAt(feature, triggerIndex);
            var position = PositionOf(trigger, filterIndex);
            var filters = trigger.Filters.ToList();
            filters[position] = CreateDefinition(options);
            return ReplaceTrigger(feature, triggerIndex, trigger with { Filters = filters });
        }, cancellationToken);
    }

    /// <summary>Removes the filter occurrence at the indexes.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="triggerIndex">The position of the trigger in declaration order, starting at 0.</param>
    /// <param name="filterIndex">The occurrence of this filter type on the trigger, starting at 0.</param>
    /// <param name="cancellationToken">The token that cancels the commit.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the job carries no trigger at the position or no filter of this type at the index.</exception>
    public Task RemoveAsync(string jobId, int triggerIndex = 0, int filterIndex = 0, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        return CommitAsync(jobId, feature =>
        {
            var trigger = TriggerAt(feature, triggerIndex);
            var position = PositionOf(trigger, filterIndex);
            var filters = trigger.Filters.ToList();
            filters.RemoveAt(position);
            return ReplaceTrigger(feature, triggerIndex, trigger with { Filters = filters });
        }, cancellationToken);
    }

    /// <summary>Serializes the options of the filter; overridden when the options need a custom persisted form.</summary>
    protected virtual string SerializeOptions(TOptions options)
    {
        return JsonSerializer.Serialize(options, TriggerJsonOptions.SerializerOptions);
    }

    /// <summary>Deserializes the persisted options of the filter; overridden when the options need a custom persisted form.</summary>
    protected virtual TOptions DeserializeOptions(string configJson)
    {
        return JsonSerializer.Deserialize<TOptions>(configJson, TriggerJsonOptions.SerializerOptions)
            ?? throw new InvalidOperationException($"The configuration of '{typeof(TFilter).FullName}' could not be read as '{typeof(TOptions).FullName}'.");
    }

    private TriggerFilterDefinition CreateDefinition(TOptions options)
    {
        return new TriggerFilterDefinition(
            typeof(TFilter).FullName!,
            typeof(TOptions).FullName,
            SerializeOptions(options));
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

    private static TriggerDefinition TriggerAt(TriggersFeature feature, int triggerIndex)
    {
        return triggerIndex >= 0 && triggerIndex < feature.Triggers.Count
            ? feature.Triggers[triggerIndex]
            : throw new ArgumentOutOfRangeException(nameof(triggerIndex), triggerIndex, $"The job carries no trigger at position {triggerIndex}.");
    }

    private static IReadOnlyList<TriggerDefinition> ReplaceTrigger(TriggersFeature feature, int triggerIndex, TriggerDefinition trigger)
    {
        var triggers = feature.Triggers.ToList();
        triggers[triggerIndex] = trigger;
        return triggers;
    }

    private IEnumerable<TriggerFilterDefinition> OccurrencesOf(TriggerDefinition trigger)
    {
        return trigger.Filters.Where(definition => string.Equals(definition.FilterType, typeof(TFilter).FullName, StringComparison.Ordinal));
    }

    private int PositionOf(TriggerDefinition trigger, int filterIndex)
    {
        var candidates = trigger.Filters.Select((definition, candidate) => (definition, candidate))
            .Where(pair => string.Equals(pair.definition.FilterType, typeof(TFilter).FullName, StringComparison.Ordinal))
            .Select(pair => pair.candidate)
            .ToList();

        return filterIndex >= 0 && filterIndex < candidates.Count
            ? candidates[filterIndex]
            : throw new ArgumentOutOfRangeException(nameof(filterIndex), filterIndex, $"The trigger carries no {typeof(TFilter).Name} at occurrence {filterIndex}.");
    }
}
