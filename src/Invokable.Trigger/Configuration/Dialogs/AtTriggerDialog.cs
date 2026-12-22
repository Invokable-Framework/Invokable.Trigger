using Invokable.Trigger;
using Invokable.Configuration;
using Invokable.WebService.UI.Builder;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Invokable.Configuration.Dialogs;

/// <summary>The configuration dialog of the at trigger: the UTC moment the trigger fires at exactly once.</summary>
public sealed class AtTriggerDialog : TriggerDialog<AtOptions>
{
    /// <inheritdoc />
    public override Type TriggerType => typeof(AtTrigger);

    /// <inheritdoc />
    public override string Title => "At";

    /// <inheritdoc />
    public override string Describe(AtOptions options) => $"At — {options.Occurrence}";

    /// <inheritdoc />
    public override object CreateDefault() => new AtOptions(DateTime.UtcNow.AddDays(7).ToString("O"));

    /// <inheritdoc />
    protected override void Build(DialogBuilder<AtOptions> dialog)
    {
        dialog.Text(o => o.Occurrence, "Moment (UTC)")
            .Required()
            .Help("The UTC moment the trigger fires at exactly once, for example 2026-12-24T18:00:00Z. A moment in the past never fires.");
    }

    /// <inheritdoc />
    protected override void Validate(AtOptions options, IDictionary<string, string> errors)
    {
        if (!DateTime.TryParse(options.Occurrence, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var occurrence))
        {
            errors["occurrence"] = "The moment is not a valid date and time, for example 2026-12-24T18:00:00Z.";
        }
        else if (occurrence < DateTime.UtcNow)
        {
            errors["occurrence"] = "The moment must be in the future; a past moment never fires.";
        }
    }
}
