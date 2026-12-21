using Invokable.Trigger;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace Invokable.Trigger.Service;

/// <summary>Keeps the trigger registrations of the jobs in memory; registrations with the same job and key replace each other.</summary>
public sealed class TriggerService : ITriggerService
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, TriggerRegistration>> registrations = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public void Register(string jobId, string key, ITrigger trigger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(trigger);

        var jobRegistrations = registrations.GetOrAdd(jobId, _ => new ConcurrentDictionary<string, TriggerRegistration>(StringComparer.Ordinal));
        jobRegistrations[key] = new TriggerRegistration(jobId, key, trigger);
    }

    /// <inheritdoc />
    public IReadOnlyList<TriggerRegistration> Read(string jobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        return registrations.TryGetValue(jobId, out var jobRegistrations)
            ? jobRegistrations.Values.ToArray()
            : Array.Empty<TriggerRegistration>();
    }

    /// <inheritdoc />
    public IReadOnlyList<TriggerRegistration> ReadAll()
    {
        return registrations.Values.SelectMany(jobRegistrations => jobRegistrations.Values).ToArray();
    }

    /// <inheritdoc />
    public bool Remove(string jobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        return registrations.TryRemove(jobId, out _);
    }
}
