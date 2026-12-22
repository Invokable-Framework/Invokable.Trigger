using Invokable.Trigger;
using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger;

/// <summary>Fires exactly once at the configured UTC moment; the engine sleeps until then.</summary>
/// <remarks>A moment that already lies in the past when the trigger is created does not fire — the trigger announces no occurrence and stays silent. An unparseable moment is treated the same way; the dialog validates the format before saving.</remarks>
public sealed class AtTrigger : IScheduledTrigger
{
    private readonly TimeProvider timeProvider;
    private DateTime? nextOccurrence;

    /// <summary>Creates the at trigger.</summary>
    /// <param name="options">The options with the UTC moment as an ISO round-trip string.</param>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    public AtTrigger(AtOptions options, TimeProvider? timeProvider = null)
    {
        options = options ?? throw new ArgumentNullException(nameof(options));

        var now = (timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        nextOccurrence = ParseOccurrence(options.Occurrence) is { } occurrence && occurrence > now ? occurrence : null;
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public DateTime? NextOccurrence => nextOccurrence;

    /// <inheritdoc />
    public Task<bool> ShouldTriggerAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        if (nextOccurrence is null)
        {
            return Task.FromResult(false);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (now < nextOccurrence)
        {
            return Task.FromResult(false);
        }

        nextOccurrence = null;
        return Task.FromResult(true);
    }

    private static DateTime? ParseOccurrence(string? occurrence)
    {
        if (string.IsNullOrWhiteSpace(occurrence))
        {
            return null;
        }

        try
        {
            var parsed = DateTime.Parse(occurrence, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

            return parsed.Kind switch
            {
                DateTimeKind.Local => parsed.ToUniversalTime(),
                DateTimeKind.Unspecified => DateTime.SpecifyKind(parsed, DateTimeKind.Utc),
                _ => parsed
            };
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
