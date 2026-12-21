using Invokable.Filter;
using Invokable.Trigger.Configuration;
using System;
using System.Globalization;
using System.Text.Json;

namespace Invokable.Trigger;

/// <summary>The DSL methods of the standard triggers and filters; they chain on the trigger-scoped builder.</summary>
public static class JobTriggerBuilderExtensions
{
    /// <summary>Adds an interval trigger: it fires on the first evaluation and then at most once per interval.</summary>
    /// <param name="builder">The trigger-scoped builder receiving the trigger.</param>
    /// <param name="interval">The minimum time between two firings.</param>
    /// <returns>The same builder, allowing filters and further declarations to be chained.</returns>
    public static IJobTriggerBuilder Interval(this IJobTriggerBuilder builder, TimeSpan interval)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddTrigger(typeof(IntervalTrigger), typeof(IntervalOptions), Serialize(new IntervalOptions(interval)));
    }

    /// <summary>Adds a daily trigger that fires once per day at the configured UTC time of day.</summary>
    /// <param name="builder">The trigger-scoped builder receiving the trigger.</param>
    /// <param name="timeOfDay">The UTC time of day, for example "10:00".</param>
    /// <returns>The same builder, allowing filters and further declarations to be chained.</returns>
    /// <exception cref="ArgumentException">Thrown when the time of day cannot be parsed.</exception>
    public static IJobTriggerBuilder Daily(this IJobTriggerBuilder builder, string timeOfDay)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(timeOfDay);

        if (!TimeOnly.TryParse(timeOfDay, CultureInfo.InvariantCulture, out var parsed))
        {
            throw new ArgumentException($"The time of day '{timeOfDay}' is not a valid time.", nameof(timeOfDay));
        }

        return builder.AddTrigger(typeof(DailyTrigger), typeof(DailyOptions), Serialize(new DailyOptions(parsed)));
    }

    /// <summary>Adds a time-window filter that vetoes executions outside the UTC window; the window is start-inclusive and end-exclusive and may cross midnight.</summary>
    /// <param name="builder">The trigger-scoped builder receiving the filter.</param>
    /// <param name="start">The UTC start of the window, for example "10:00".</param>
    /// <param name="end">The UTC end of the window, for example "12:00".</param>
    /// <returns>The same builder, allowing further filters to be chained.</returns>
    /// <exception cref="ArgumentException">Thrown when a window boundary cannot be parsed.</exception>
    public static IJobTriggerBuilder TimeWindowFilter(this IJobTriggerBuilder builder, string start, string end)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(start);
        ArgumentException.ThrowIfNullOrWhiteSpace(end);

        if (!TimeOnly.TryParse(start, CultureInfo.InvariantCulture, out var parsedStart))
        {
            throw new ArgumentException($"The window start '{start}' is not a valid time.", nameof(start));
        }

        if (!TimeOnly.TryParse(end, CultureInfo.InvariantCulture, out var parsedEnd))
        {
            throw new ArgumentException($"The window end '{end}' is not a valid time.", nameof(end));
        }

        return builder.AddFilter(typeof(TimeWindowFilter), typeof(TimeWindowOptions), Serialize(new TimeWindowOptions(parsedStart, parsedEnd)));
    }

    private static string Serialize<TOptions>(TOptions options)
    {
        return JsonSerializer.Serialize(options, TriggerJsonOptions.SerializerOptions);
    }
}
