using Invokable.Trigger;
using Invokable.Configuration;
using Invokable.WebService.UI.Builder;
using System;
using System.Collections.Generic;

namespace Invokable.Configuration.Dialogs;

/// <summary>The configuration dialog of the event trigger: the event type and the optional source job.</summary>
public sealed class EventTriggerDialog : TriggerDialog<EventOptions>
{
    /// <inheritdoc />
    public override Type TriggerType => typeof(EventTrigger);

    /// <inheritdoc />
    public override string Title => "Event";

    /// <inheritdoc />
    public override string Describe(EventOptions options) => string.IsNullOrWhiteSpace(options.SourceJobId)
        ? $"Event — {options.EventType}"
        : $"Event — {options.EventType} (job {options.SourceJobId})";

    /// <inheritdoc />
    public override object CreateDefault() => new EventOptions(string.Empty);

    /// <inheritdoc />
    protected override void Build(DialogBuilder<EventOptions> dialog)
    {
        dialog.Text(o => o.EventType, "Event type")
            .Required()
            .Help("The full name of the event type, for example MyApp.Events.OrderReceivedEvent.");

        dialog.Text(o => o.SourceJobId, "Source job (optional)")
            .Help("Reacts only to events of this job; empty reacts to every source.");
    }

    /// <inheritdoc />
    protected override void Validate(EventOptions options, IDictionary<string, string> errors)
    {
        if (string.IsNullOrWhiteSpace(options.EventType))
        {
            errors["eventType"] = "The event type must not be empty.";
        }
    }
}
