using Invokable.Configuration;
using Invokable.WebService.UI.Builder;
using System;
using System.Collections.Generic;
using Invokable.Trigger;
using Invokable.TriggerFilter;

namespace Invokable.Configuration.Dialogs;

/// <summary>The configuration dialog of the days filter: the days as checkboxes.</summary>
public sealed class DayOfWeekFilterDialog : TriggerFilterDialog<DaysFilterOptions>
{
    /// <inheritdoc />
    public override Type FilterType => typeof(DayOfWeekFilter);

    /// <inheritdoc />
    public override string Title => "Days";

    /// <inheritdoc />
    public override string Describe(DaysFilterOptions options)
    {
        var days = new List<string>();
        if (options.Monday) days.Add("Mo");
        if (options.Tuesday) days.Add("Tu");
        if (options.Wednesday) days.Add("We");
        if (options.Thursday) days.Add("Th");
        if (options.Friday) days.Add("Fr");
        if (options.Saturday) days.Add("Sa");
        if (options.Sunday) days.Add("Su");

        return days.Count == 0 ? "Days — none" : $"Days — {string.Join(", ", days)}";
    }

    /// <inheritdoc />
    public override object CreateDefault() => DaysFilterOptions.FromMask(Weekdays.Workdays);

    /// <inheritdoc />
    protected override void Build(DialogBuilder<DaysFilterOptions> dialog)
    {
        dialog.Boolean(o => o.Monday, "Monday");
        dialog.Boolean(o => o.Tuesday, "Tuesday");
        dialog.Boolean(o => o.Wednesday, "Wednesday");
        dialog.Boolean(o => o.Thursday, "Thursday");
        dialog.Boolean(o => o.Friday, "Friday");
        dialog.Boolean(o => o.Saturday, "Saturday");
        dialog.Boolean(o => o.Sunday, "Sunday");
    }

    /// <inheritdoc />
    protected override void Validate(DaysFilterOptions options, IDictionary<string, string> errors)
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
