using Invokable;
using Invokable.Trigger;
using Invokable.Configuration;
using Invokable.WebService.UI.Builder;
using System;
using System.Collections.Generic;

namespace Invokable.Configuration.Dialogs;

/// <summary>The configuration dialog of the interval trigger.</summary>
public sealed class IntervalTriggerDialog : TriggerDialog<IntervalOptions>
{
    /// <inheritdoc />
    public override Type TriggerType => typeof(IntervalTrigger);

    /// <inheritdoc />
    public override string Title => "Interval";

    /// <inheritdoc />
    public override string Describe(IntervalOptions options) => $"Interval — {options.Interval}";

    /// <inheritdoc />
    public override object CreateDefault() => new IntervalOptions(TimeSpan.FromMinutes(5));

    /// <inheritdoc />
    protected override void Build(DialogBuilder<IntervalOptions> dialog)
    {
        dialog.Duration(o => o.Interval, "Interval")
            .Required()
            .Help("The minimum time between two firings, for example 00:05:00.");
    }

    /// <inheritdoc />
    protected override void Validate(IntervalOptions options, IDictionary<string, string> errors)
    {
        if (options.Interval <= TimeSpan.Zero)
        {
            errors["interval"] = "The interval must be positive, for example 00:05:00.";
        }
    }
}
