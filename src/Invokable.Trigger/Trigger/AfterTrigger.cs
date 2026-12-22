using Invokable.Trigger;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger;

/// <summary>Fires exactly once after the configured delay from the registration of the job; the engine sleeps until then.</summary>
public sealed class AfterTrigger : IScheduledTrigger
{
    private readonly TimeProvider timeProvider;
    private DateTime? nextOccurrence;

    /// <summary>Creates the after trigger.</summary>
    /// <param name="options">The options with the delay from the registration.</param>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the delay is not positive.</exception>
    public AfterTrigger(AfterOptions options, TimeProvider? timeProvider = null)
    {
        options = options ?? throw new ArgumentNullException(nameof(options));

        if (options.Delay <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.Delay, "The delay must be positive.");
        }

        nextOccurrence = (timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime.Add(options.Delay);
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
}
