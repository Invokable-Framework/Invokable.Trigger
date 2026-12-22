using Invokable.Configuration.Dialogs;
using Invokable.WebService.UI.Builder;
using System;
using System.Collections.Generic;

namespace Invokable.Trigger.Abstractions.Test;

/// <summary>The dialog of the test trigger; it exercises the options mechanics of the dialog base.</summary>
public sealed class TestTriggerDialog : TriggerDialog<TestTriggerOptions>
{
    /// <inheritdoc />
    public override Type TriggerType => typeof(TestTrigger);

    /// <inheritdoc />
    public override string Title => "Test";

    /// <inheritdoc />
    public override string Describe(TestTriggerOptions options) => $"Test — {options.Value}";

    /// <inheritdoc />
    public override object CreateDefault() => new TestTriggerOptions(1);

    /// <inheritdoc />
    protected override void Build(DialogBuilder<TestTriggerOptions> dialog)
    {
        dialog.Number(o => o.Value, "Value").Required();
    }

    /// <inheritdoc />
    protected override void Validate(TestTriggerOptions options, IDictionary<string, string> errors)
    {
        if (options.Value < 1)
        {
            errors["value"] = "The value must be at least 1.";
        }
    }
}
