using Invokable.Configuration.Dialogs;
using Invokable.Configuration;
using Invokable.WebService.UI.Builder;
using System;

namespace Invokable.TriggerFilter;

/// <summary>The configuration dialog of the time-window filter.</summary>
public sealed class TimeWindowFilterDialog : TriggerFilterDialog<TimeWindowOptions>
{
    /// <inheritdoc />
    public override Type FilterType => typeof(TimeWindowFilter);

    /// <inheritdoc />
    public override string Title => "Time window";

    /// <inheritdoc />
    public override string Describe(TimeWindowOptions options) => $"Time window — {options.Start:HH:mm}–{options.End:HH:mm} UTC";

    /// <inheritdoc />
    public override object CreateDefault() => new TimeWindowOptions(new TimeOnly(8, 0), new TimeOnly(18, 0));

    /// <inheritdoc />
    protected override void Build(DialogBuilder<TimeWindowOptions> dialog)
    {
        dialog.Time(o => o.Start, "Start (UTC)")
            .Required()
            .Help("The start of the window, inclusive; for example 08:00.");

        dialog.Time(o => o.End, "End (UTC)")
            .Required()
            .Help("The end of the window, exclusive; a start after the end crosses midnight, for example 22:00 – 06:00.");
    }
}
