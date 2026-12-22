using Invokable.Trigger;
using System;

namespace Invokable.TriggerFilter;

/// <summary>The options of the days filter.</summary>
/// <param name="Monday">Whether the execution may run on Mondays.</param>
/// <param name="Tuesday">Whether the execution may run on Tuesdays.</param>
/// <param name="Wednesday">Whether the execution may run on Wednesdays.</param>
/// <param name="Thursday">Whether the execution may run on Thursdays.</param>
/// <param name="Friday">Whether the execution may run on Fridays.</param>
/// <param name="Saturday">Whether the execution may run on Saturdays.</param>
/// <param name="Sunday">Whether the execution may run on Sundays.</param>
public sealed record DaysFilterOptions(
    bool Monday,
    bool Tuesday,
    bool Wednesday,
    bool Thursday,
    bool Friday,
    bool Saturday,
    bool Sunday)
{
    /// <summary>Creates the options from a day mask.</summary>
    /// <param name="days">The day mask.</param>
    public static DaysFilterOptions FromMask(Weekdays days)
    {
        return new DaysFilterOptions(
            days.HasFlag(Weekdays.Monday),
            days.HasFlag(Weekdays.Tuesday),
            days.HasFlag(Weekdays.Wednesday),
            days.HasFlag(Weekdays.Thursday),
            days.HasFlag(Weekdays.Friday),
            days.HasFlag(Weekdays.Saturday),
            days.HasFlag(Weekdays.Sunday));
    }

    /// <summary>Gets the enabled days as a mask.</summary>
    public Weekdays Mask => (Monday ? Weekdays.Monday : Weekdays.None)
        | (Tuesday ? Weekdays.Tuesday : Weekdays.None)
        | (Wednesday ? Weekdays.Wednesday : Weekdays.None)
        | (Thursday ? Weekdays.Thursday : Weekdays.None)
        | (Friday ? Weekdays.Friday : Weekdays.None)
        | (Saturday ? Weekdays.Saturday : Weekdays.None)
        | (Sunday ? Weekdays.Sunday : Weekdays.None);
}
