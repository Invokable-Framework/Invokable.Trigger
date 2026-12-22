using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger;

/// <summary>Fires once per day at the configured UTC time of day; the engine sleeps until the next occurrence.</summary>
/// <remarks>The occurrence is computed at construction; a run missed while the application was down fires on the next evaluation after the start.</remarks>
public sealed class DailyTrigger : IScheduledTrigger
{
    private readonly TimeOnly timeOfDay;
    private readonly TimeProvider timeProvider;
    private DateTime nextOccurrence;

    /// <summary>Creates the daily trigger.</summary>
    /// <param name="options">The options with the UTC time of day.</param>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    public DailyTrigger(DailyOptions options, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        timeOfDay = options.TimeOfDay;
        this.timeProvider = timeProvider ?? TimeProvider.System;
        nextOccurrence = ComputeNext(this.timeProvider.GetUtcNow().UtcDateTime);
    }

    /// <inheritdoc />
    public DateTime? NextOccurrence => nextOccurrence;

    /// <inheritdoc />
    public Task<bool> ShouldTriggerAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (now < nextOccurrence)
        {
            return Task.FromResult(false);
        }

        nextOccurrence = ComputeNext(now);
        return Task.FromResult(true);
    }

    private DateTime ComputeNext(DateTime now)
    {
        var todayAtTime = now.Date.Add(timeOfDay.ToTimeSpan());
        return todayAtTime > now ? todayAtTime : todayAtTime.AddDays(1);
    }
}
