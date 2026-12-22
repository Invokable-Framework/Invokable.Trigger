using Invokable.Trigger;
using Invokable.Configuration;
using Invokable.WebService.UI.Builder;
using System;
using System.Collections.Generic;

namespace Invokable.Configuration.Dialogs;

/// <summary>The configuration dialog of the after trigger: the delay from the registration of the job.</summary>
public sealed class AfterTriggerDialog : TriggerDialog<AfterOptions>
{
    /// <inheritdoc />
    public override Type TriggerType => typeof(AfterTrigger);

    /// <inheritdoc />
    public override string Title => "After";

    /// <inheritdoc />
    public override string Describe(AfterOptions options) => $"After — {options.Delay}";

    /// <inheritdoc />
    public override object CreateDefault() => new AfterOptions(TimeSpan.FromMinutes(30));

    /// <inheritdoc />
    protected override void Build(DialogBuilder<AfterOptions> dialog)
    {
        dialog.Duration(o => o.Delay, "Delay")
            .Required()
            .Help("The time between the registration of the job and its single firing, for example 00:30:00.");
    }

    /// <inheritdoc />
    protected override void Validate(AfterOptions options, IDictionary<string, string> errors)
    {
        if (options.Delay <= TimeSpan.Zero)
        {
            errors["delay"] = "The delay must be positive, for example 00:30:00.";
        }
    }
}
