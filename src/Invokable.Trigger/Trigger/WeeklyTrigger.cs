using Invokable.Trigger;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger;

/// <summary>Fires once per day at the configured UTC time, but only on the enabled days of the week; the engine sleeps until the next occurrence.</summary>
/// <remarks>A weekly trigger without an enabled day never fires (<see cref="NextOccurrence"/> is <see langword="null"/>); the dialog prevents that configuration.</remarks>
public sealed class WeeklyTrigger : IScheduledTrigger
{
    private readonly WeeklyOptions options;
    private readonly TimeProvider timeProvider;
    private DateTime? nextOccurrence;

    /// <summary>Creates the weekly trigger.</summary>
    /// <param name="options">The options with the enabled days and the UTC time of day.</param>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    public WeeklyTrigger(WeeklyOptions options, TimeProvider? timeProvider = null)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.timeProvider = timeProvider ?? TimeProvider.System;
        nextOccurrence = ComputeNext(this.timeProvider.GetUtcNow().UtcDateTime);
    }

    /// <inheritdoc />
    public DateTime? NextOccurrence => nextOccurrence;

    /// <inheritdoc />
    public Task<bool> ShouldTriggerAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (nextOccurrence is null || now < nextOccurrence)
        {
            return Task.FromResult(false);
        }

        nextOccurrence = ComputeNext(now);
        return Task.FromResult(true);
    }

    private DateTime? ComputeNext(DateTime now)
    {
        for (var day = 0; day < 8; day++)
        {
            var candidate = now.Date.AddDays(day).Add(options.TimeOfDay.ToTimeSpan());
            if (candidate > now && options.IsEnabled(candidate.DayOfWeek))
            {
                return candidate;
            }
        }

        return null;
    }
}
