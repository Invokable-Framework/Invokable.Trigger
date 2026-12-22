using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger;

/// <summary>Fires on the first evaluation and then at most once per configured interval; the trigger keeps its own firing state.</summary>
/// <remarks>The first evaluation fires immediately — the interval measures between two firings, not from the registration.</remarks>
public sealed class IntervalTrigger : ITrigger
{
    private readonly TimeSpan interval;
    private readonly TimeProvider timeProvider;
    private DateTime? lastFired;

    /// <summary>Creates the interval trigger.</summary>
    /// <param name="options">The options with the interval between two firings.</param>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the interval is not positive.</exception>
    public IntervalTrigger(IntervalOptions options, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.Interval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.Interval, "The interval must be positive.");
        }

        interval = options.Interval;
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public Task<bool> ShouldTriggerAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (lastFired.HasValue && now - lastFired.Value < interval)
        {
            return Task.FromResult(false);
        }

        lastFired = now;
        return Task.FromResult(true);
    }
}
