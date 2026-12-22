using Invokable.Trigger;
using Invokable.Configuration;
using Invokable.WebService.UI.Builder;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Invokable.Configuration.Dialogs;

/// <summary>The configuration dialog of the weekly trigger: the days as checkboxes and the UTC time of day.</summary>
public sealed class WeeklyTriggerDialog : TriggerDialog<WeeklyOptions>
{
    /// <inheritdoc />
    public override Type TriggerType => typeof(WeeklyTrigger);

    /// <inheritdoc />
    public override string Title => "Weekly";

    /// <inheritdoc />
    public override string Describe(WeeklyOptions options)
    {
        var days = new List<string>();
        if (options.Monday) days.Add("Mo");
        if (options.Tuesday) days.Add("Tu");
        if (options.Wednesday) days.Add("We");
        if (options.Thursday) days.Add("Th");
        if (options.Friday) days.Add("Fr");
        if (options.Saturday) days.Add("Sa");
        if (options.Sunday) days.Add("Su");

        return days.Count == 0
            ? "Weekly — no days"
            : $"Weekly — {string.Join(", ", days)} — {options.TimeOfDay:HH:mm} UTC";
    }

    /// <inheritdoc />
    public override object CreateDefault() => WeeklyOptions.FromMask(Weekdays.Workdays, new TimeOnly(6, 0));

    /// <inheritdoc />
    protected override void Build(DialogBuilder<WeeklyOptions> dialog)
    {
        dialog.Boolean(o => o.Monday, "Monday");
        dialog.Boolean(o => o.Tuesday, "Tuesday");
        dialog.Boolean(o => o.Wednesday, "Wednesday");
        dialog.Boolean(o => o.Thursday, "Thursday");
        dialog.Boolean(o => o.Friday, "Friday");
        dialog.Boolean(o => o.Saturday, "Saturday");
        dialog.Boolean(o => o.Sunday, "Sunday");
        dialog.Time(o => o.TimeOfDay, "Time (UTC)").Required();
    }

    /// <inheritdoc />
    protected override void Validate(WeeklyOptions options, IDictionary<string, string> errors)
    {
        if (!options.Mask.HasFlag(Weekdays.Monday)
            && !options.Mask.HasFlag(Weekdays.Tuesday)
            && !options.Mask.HasFlag(Weekdays.Wednesday)
            && !options.Mask.HasFlag(Weekdays.Thursday)
            && !options.Mask.HasFlag(Weekdays.Friday)
            && !options.Mask.HasFlag(Weekdays.Saturday)
            && !options.Mask.HasFlag(Weekdays.Sunday))
        {
            errors["monday"] = "Select at least one day.";
        }
    }
}
