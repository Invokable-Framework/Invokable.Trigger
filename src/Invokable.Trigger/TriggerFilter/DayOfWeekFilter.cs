using Invokable.Trigger;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.TriggerFilter;

/// <summary>Vetoes executions outside the enabled days of the week (UTC); an allow-list, consistent with the time window.</summary>
public sealed class DayOfWeekFilter : ITriggerFilter
{
    private readonly DaysFilterOptions options;
    private readonly TimeProvider timeProvider;

    /// <summary>Creates the days filter.</summary>
    /// <param name="options">The options with the enabled days.</param>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    public DayOfWeekFilter(DaysFilterOptions options, TimeProvider? timeProvider = null)
    {
        options = options ?? throw new ArgumentNullException(nameof(options));
        this.options = options;
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public Task<bool> ShouldExecuteAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        var today = timeProvider.GetUtcNow().UtcDateTime.DayOfWeek;

        return Task.FromResult(options.Mask.HasFlag(WeeklyOptions.ToWeekdays(today)));
    }
}
