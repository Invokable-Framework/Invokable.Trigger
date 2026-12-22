using Invokable.Trigger;
using Invokable.Configuration;
using Invokable.WebService.UI.Builder;
using System;

namespace Invokable.Configuration.Dialogs;

/// <summary>The configuration dialog of the daily trigger.</summary>
public sealed class DailyTriggerDialog : TriggerDialog<DailyOptions>
{
    /// <inheritdoc />
    public override Type TriggerType => typeof(DailyTrigger);

    /// <inheritdoc />
    public override string Title => "Daily";

    /// <inheritdoc />
    public override string Describe(DailyOptions options) => $"Daily — {options.TimeOfDay:HH:mm} UTC";

    /// <inheritdoc />
    public override object CreateDefault() => new DailyOptions(new TimeOnly(6, 0));

    /// <inheritdoc />
    protected override void Build(DialogBuilder<DailyOptions> dialog)
    {
        dialog.Time(o => o.TimeOfDay, "Time (UTC)")
            .Required()
            .Help("The UTC time of day the trigger fires at, for example 06:00.");
    }
}
