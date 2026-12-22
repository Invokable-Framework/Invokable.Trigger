using Invokable.Trigger;
using Invokable.Configuration;
using Invokable.WebService.UI.Builder;
using System;

namespace Invokable.Configuration.Dialogs;

/// <summary>The configuration dialog of the on-failure trigger; the trigger takes no configuration, so the form is empty.</summary>
public sealed class OnFailureDialog : TriggerDialog<OnFailureOptions>
{
    /// <inheritdoc />
    public override Type TriggerType => typeof(OnFailureTrigger);

    /// <inheritdoc />
    public override string Title => "On failure";

    /// <inheritdoc />
    public override string Describe(OnFailureOptions options) => "On failure";

    /// <inheritdoc />
    public override object CreateDefault() => new OnFailureOptions();

    /// <inheritdoc />
    protected override void Build(DialogBuilder<OnFailureOptions> dialog)
    {
    }
}
