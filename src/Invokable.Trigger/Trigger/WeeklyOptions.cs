using Invokable.Trigger;
using System;

namespace Invokable.Trigger;

/// <summary>The options of the weekly trigger.</summary>
/// <param name="Monday">Whether the trigger fires on Mondays.</param>
/// <param name="Tuesday">Whether the trigger fires on Tuesdays.</param>
/// <param name="Wednesday">Whether the trigger fires on Wednesdays.</param>
/// <param name="Thursday">Whether the trigger fires on Thursdays.</param>
/// <param name="Friday">Whether the trigger fires on Fridays.</param>
/// <param name="Saturday">Whether the trigger fires on Saturdays.</param>
/// <param name="Sunday">Whether the trigger fires on Sundays.</param>
/// <param name="TimeOfDay">The UTC time of day the trigger fires at.</param>
public sealed record WeeklyOptions(
    bool Monday,
    bool Tuesday,
    bool Wednesday,
    bool Thursday,
    bool Friday,
    bool Saturday,
    bool Sunday,
    TimeOnly TimeOfDay)
{
    /// <summary>Creates the options from a day mask.</summary>
    /// <param name="days">The day mask.</param>
    /// <param name="timeOfDay">The UTC time of day.</param>
    public static WeeklyOptions FromMask(Weekdays days, TimeOnly timeOfDay)
    {
        return new WeeklyOptions(
            days.HasFlag(Weekdays.Monday),
            days.HasFlag(Weekdays.Tuesday),
            days.HasFlag(Weekdays.Wednesday),
            days.HasFlag(Weekdays.Thursday),
            days.HasFlag(Weekdays.Friday),
            days.HasFlag(Weekdays.Saturday),
            days.HasFlag(Weekdays.Sunday),
            timeOfDay);
    }

    /// <summary>Gets the enabled days as a mask.</summary>
    public Weekdays Mask => (Monday ? Weekdays.Monday : Weekdays.None)
        | (Tuesday ? Weekdays.Tuesday : Weekdays.None)
        | (Wednesday ? Weekdays.Wednesday : Weekdays.None)
        | (Thursday ? Weekdays.Thursday : Weekdays.None)
        | (Friday ? Weekdays.Friday : Weekdays.None)
        | (Saturday ? Weekdays.Saturday : Weekdays.None)
        | (Sunday ? Weekdays.Sunday : Weekdays.None);

    /// <summary>Gets whether the day of week is enabled.</summary>
    /// <param name="dayOfWeek">The day of week.</param>
    public bool IsEnabled(DayOfWeek dayOfWeek)
    {
        return Mask.HasFlag(ToWeekdays(dayOfWeek));
    }

    /// <summary>Converts a <see cref="DayOfWeek"/> to the mask flag.</summary>
    public static Weekdays ToWeekdays(DayOfWeek dayOfWeek)
    {
        return dayOfWeek switch
        {
            DayOfWeek.Monday => Weekdays.Monday,
            DayOfWeek.Tuesday => Weekdays.Tuesday,
            DayOfWeek.Wednesday => Weekdays.Wednesday,
            DayOfWeek.Thursday => Weekdays.Thursday,
            DayOfWeek.Friday => Weekdays.Friday,
            DayOfWeek.Saturday => Weekdays.Saturday,
            _ => Weekdays.Sunday
        };
    }
}
