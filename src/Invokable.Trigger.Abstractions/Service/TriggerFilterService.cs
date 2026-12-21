using Invokable.Trigger;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace Invokable.Trigger.Service;

/// <summary>Keeps the filter instances of the trigger registrations in memory; sets with the same job and key replace each other.</summary>
public sealed class TriggerFilterService : ITriggerFilterService
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, IReadOnlyList<ITriggerFilter>>> filters = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public void Register(string jobId, string key, IReadOnlyList<ITriggerFilter> filterSet)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(filterSet);

        var jobFilters = filters.GetOrAdd(jobId, _ => new ConcurrentDictionary<string, IReadOnlyList<ITriggerFilter>>(StringComparer.Ordinal));
        jobFilters[key] = filterSet.ToArray();
    }

    /// <inheritdoc />
    public IReadOnlyList<ITriggerFilter> Read(string jobId, string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return filters.TryGetValue(jobId, out var jobFilters) && jobFilters.TryGetValue(key, out var filterSet)
            ? filterSet
            : Array.Empty<ITriggerFilter>();
    }

    /// <inheritdoc />
    public bool Remove(string jobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        return filters.TryRemove(jobId, out _);
    }
}
