using Invokable.Trigger;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.TriggerFilter;

/// <summary>Vetoes executions outside the configured UTC time window; the window is start-inclusive and end-exclusive and may cross midnight.</summary>
public sealed class TimeWindowFilter : ITriggerFilter
{
    private readonly TimeOnly start;
    private readonly TimeOnly end;
    private readonly TimeProvider timeProvider;

    /// <summary>Creates the time-window filter.</summary>
    /// <param name="options">The options with the UTC window boundaries.</param>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    public TimeWindowFilter(TimeWindowOptions options, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        start = options.Start;
        end = options.End;
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public Task<bool> ShouldExecuteAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        var now = TimeOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        if (start == end)
        {
            return Task.FromResult(false);
        }

        var within = start < end
            ? now >= start && now < end
            : now >= start || now < end;

        return Task.FromResult(within);
    }
}
