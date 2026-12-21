using System;
using System.Collections.Generic;

namespace Invokable.Trigger;

/// <summary>One recorded signal of the trigger signal service.</summary>
/// <param name="EventType">The full name of the event type that was signaled.</param>
/// <param name="SourceJobId">The identifier of the job the event originated from, or <see langword="null"/> when the event carries no job.</param>
/// <param name="Detail">The event detail, for example the lifecycle kind of a job execution event, or <see langword="null"/>.</param>
/// <param name="Timestamp">The UTC moment the signal arrived.</param>
public sealed record TriggerSignal(string EventType, string? SourceJobId, string? Detail, DateTime Timestamp);

/// <summary>Collects the signals the event triggers react to; any code can signal, and the triggers consume the signals since their last firing.</summary>
/// <remarks>The buffer prunes signals older than the retention (ten minutes), so its memory stays bounded even for chatty event sources.</remarks>
public sealed class TriggerSignalService
{
    private static readonly TimeSpan Retention = TimeSpan.FromMinutes(10);

    private readonly object syncRoot = new object();
    private readonly Dictionary<string, List<TriggerSignal>> signals = new Dictionary<string, List<TriggerSignal>>(StringComparer.Ordinal);
    private readonly TimeProvider timeProvider;

    /// <summary>Creates the signal service.</summary>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    public TriggerSignalService(TimeProvider? timeProvider = null)
    {
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>Records a signal for the event type.</summary>
    /// <param name="eventType">The full name of the event type.</param>
    /// <param name="sourceJobId">The identifier of the job the event originated from, or <see langword="null"/>.</param>
    /// <param name="detail">The event detail, for example the lifecycle kind of a job execution event, or <see langword="null"/>.</param>
    public void Signal(string eventType, string? sourceJobId = null, string? detail = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);

        lock (syncRoot)
        {
            if (!signals.TryGetValue(eventType, out var list))
            {
                list = new List<TriggerSignal>();
                signals[eventType] = list;
            }

            list.Add(new TriggerSignal(eventType, sourceJobId, detail, timeProvider.GetUtcNow().UtcDateTime));
            PruneLocked();
        }
    }

    /// <summary>Gets whether a signal for the event type arrived after the supplied moment.</summary>
    /// <param name="eventType">The full name of the event type.</param>
    /// <param name="since">The moment the consumer last checked.</param>
    /// <param name="sourceJobId">The optional source job filter; <see langword="null"/> matches every source.</param>
    /// <param name="detail">The optional detail filter; <see langword="null"/> matches every detail.</param>
    /// <returns><see langword="true"/> when a matching signal arrived after <paramref name="since"/>.</returns>
    public bool HasSignalSince(string eventType, DateTime since, string? sourceJobId = null, string? detail = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);

        lock (syncRoot)
        {
            if (!signals.TryGetValue(eventType, out var list))
            {
                return false;
            }

            foreach (var signal in list)
            {
                if (signal.Timestamp <= since)
                {
                    continue;
                }

                if (sourceJobId is not null && !string.Equals(signal.SourceJobId, sourceJobId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (detail is not null && !string.Equals(signal.Detail, detail, StringComparison.Ordinal))
                {
                    continue;
                }

                return true;
            }

            return false;
        }
    }

    private void PruneLocked()
    {
        var cutoff = timeProvider.GetUtcNow().UtcDateTime - Retention;

        foreach (var eventType in signals.Keys)
        {
            if (signals[eventType].RemoveAll(signal => signal.Timestamp < cutoff) > 0 && signals[eventType].Count == 0)
            {
                signals.Remove(eventType);
            }
        }
    }
}
