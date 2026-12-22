using System.Collections.Generic;

namespace Invokable.Configuration.Dialogs;

/// <summary>The values of the triggers dialog: the configured triggers of the job and the type of a trigger to add.</summary>
/// <param name="Triggers">The configured triggers of the job; the dialog restructures this list in place when entries are added or removed.</param>
/// <param name="AddType">The trigger type selected in the add-picker.</param>
public sealed record TriggersValues(List<TriggerEntryValues> Triggers, string? AddType = null);
