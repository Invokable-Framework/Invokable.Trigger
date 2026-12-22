using Invokable.Observability;
using System;
using System.Globalization;
using System.Text.Json;
using Invokable.Configuration;
using Invokable.TriggerFilter;
using Invokable.Trigger;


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

    /// <summary>Adds a weekly trigger that fires on the enabled days of the week at the configured UTC time.</summary>
    /// <param name="builder">The trigger-scoped builder receiving the trigger.</param>
    /// <param name="days">The days of week the trigger fires on.</param>
    /// <param name="timeOfDay">The UTC time of day, for example "06:00".</param>
    /// <returns>The same builder, allowing filters and further declarations to be chained.</returns>
    /// <exception cref="ArgumentException">Thrown when the time of day cannot be parsed.</exception>
    public static IJobTriggerBuilder Weekly(this IJobTriggerBuilder builder, Weekdays days, string timeOfDay)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(timeOfDay);

        if (!TimeOnly.TryParse(timeOfDay, CultureInfo.InvariantCulture, out var parsed))
        {
            throw new ArgumentException($"The time of day '{timeOfDay}' is not a valid time.", nameof(timeOfDay));
        }

        return builder.AddTrigger(typeof(WeeklyTrigger), typeof(WeeklyOptions), Serialize(WeeklyOptions.FromMask(days, parsed)));
    }

    /// <summary>Adds an at trigger that fires exactly once at the configured UTC moment; a moment in the past does not fire.</summary>
    /// <param name="builder">The trigger-scoped builder receiving the trigger.</param>
    /// <param name="occurrence">The UTC moment, for example "2026-12-24T18:00:00Z".</param>
    /// <returns>The same builder, allowing filters and further declarations to be chained.</returns>
    /// <exception cref="ArgumentException">Thrown when the moment cannot be parsed.</exception>
    public static IJobTriggerBuilder At(this IJobTriggerBuilder builder, string occurrence)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(occurrence);

        if (!DateTime.TryParse(occurrence, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
        {
            throw new ArgumentException($"The moment '{occurrence}' is not a valid date and time.", nameof(occurrence));
        }

        return builder.AddTrigger(typeof(AtTrigger), typeof(AtOptions), Serialize(new AtOptions(occurrence)));
    }

    /// <summary>Adds an after trigger that fires exactly once after the configured delay from the registration of the job.</summary>
    /// <param name="builder">The trigger-scoped builder receiving the trigger.</param>
    /// <param name="delay">The delay from the registration; must be positive.</param>
    /// <returns>The same builder, allowing filters and further declarations to be chained.</returns>
    public static IJobTriggerBuilder After(this IJobTriggerBuilder builder, TimeSpan delay)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddTrigger(typeof(AfterTrigger), typeof(AfterOptions), Serialize(new AfterOptions(delay)));
    }

    /// <summary>Adds an on-failure trigger that fires when the last execution of the job failed; the retry loop with the trigger's own guard.</summary>
    /// <param name="builder">The trigger-scoped builder receiving the trigger.</param>
    /// <returns>The same builder, allowing filters and further declarations to be chained.</returns>
    public static IJobTriggerBuilder OnFailure(this IJobTriggerBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddTrigger(typeof(OnFailureTrigger));
    }

    /// <summary>Adds a file trigger that fires when a matching file in the directory changed or appeared since the last firing; the job discovers the files itself.</summary>
    /// <param name="builder">The trigger-scoped builder receiving the trigger.</param>
    /// <param name="directory">The directory the trigger watches.</param>
    /// <param name="pattern">The file name pattern; the default watches every file.</param>
    /// <returns>The same builder, allowing filters and further declarations to be chained.</returns>
    public static IJobTriggerBuilder FileWatcher(this IJobTriggerBuilder builder, string directory, string pattern = "*.*")
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        return builder.AddTrigger(typeof(FileTrigger), typeof(FileTriggerOptions), Serialize(new FileTriggerOptions(directory, pattern)));
    }

    /// <summary>Adds an event trigger that fires when an event of the supplied type was published since the last firing.</summary>
    /// <typeparam name="TEvent">The event type the trigger reacts to.</typeparam>
    /// <param name="builder">The trigger-scoped builder receiving the trigger.</param>
    /// <returns>The same builder, allowing filters and further declarations to be chained.</returns>
    public static IJobTriggerBuilder OnEvent<TEvent>(this IJobTriggerBuilder builder)
        where TEvent : IInvokableEvent
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddTrigger(typeof(EventTrigger), typeof(EventOptions), Serialize(new EventOptions(typeof(TEvent).FullName!)));
    }

    /// <summary>Adds an event trigger that fires when an event of the supplied event type name was published since the last firing.</summary>
    /// <param name="builder">The trigger-scoped builder receiving the trigger.</param>
    /// <param name="eventType">The full name of the event type.</param>
    /// <param name="sourceJobId">The optional identifier of the job the event must originate from.</param>
    /// <returns>The same builder, allowing filters and further declarations to be chained.</returns>
    public static IJobTriggerBuilder OnEvent(this IJobTriggerBuilder builder, string eventType, string? sourceJobId = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);

        return builder.AddTrigger(typeof(EventTrigger), typeof(EventOptions), Serialize(new EventOptions(eventType, sourceJobId)));
    }

    /// <summary>Adds a job event trigger that fires when the source job's execution reached the configured lifecycle kind; the successor chain.</summary>
    /// <param name="builder">The trigger-scoped builder receiving the trigger.</param>
    /// <param name="sourceJobId">The identifier of the job whose execution the trigger reacts to.</param>
    /// <param name="type">The lifecycle kind of the source execution.</param>
    /// <returns>The same builder, allowing filters and further declarations to be chained.</returns>
    public static IJobTriggerBuilder OnJobEvent(this IJobTriggerBuilder builder, string sourceJobId, JobExecutionEventType type)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceJobId);

        return builder.AddTrigger(typeof(JobEventTrigger), typeof(JobEventOptions), Serialize(new JobEventOptions(sourceJobId, type)));
    }

    /// <summary>Adds a days filter that vetoes executions outside the enabled days of the week (UTC).</summary>
    /// <param name="builder">The trigger-scoped builder receiving the filter.</param>
    /// <param name="days">The days of week the execution may run on.</param>
    /// <returns>The same builder, allowing further filters to be chained.</returns>
    public static IJobTriggerBuilder DaysFilter(this IJobTriggerBuilder builder, Weekdays days)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddFilter(typeof(DayOfWeekFilter), typeof(DaysFilterOptions), Serialize(DaysFilterOptions.FromMask(days)));
    }

    /// <summary>Adds a max-executions filter that vetoes executions once the job reached the limit within the sliding window; the counting is based on the recorded job tasks.</summary>
    /// <param name="builder">The trigger-scoped builder receiving the filter.</param>
    /// <param name="limit">The maximum number of executions within the window.</param>
    /// <param name="window">The size of the sliding window.</param>
    /// <returns>The same builder, allowing further filters to be chained.</returns>
    public static IJobTriggerBuilder MaxExecutions(this IJobTriggerBuilder builder, int limit, TimeSpan window)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddFilter(typeof(MaxExecutionsFilter), typeof(MaxExecutionsOptions), Serialize(new MaxExecutionsOptions(limit, window)));
    }

    private static string Serialize<TOptions>(TOptions options)
    {
        return JsonSerializer.Serialize(options, TriggerJsonOptions.SerializerOptions);
    }
}
