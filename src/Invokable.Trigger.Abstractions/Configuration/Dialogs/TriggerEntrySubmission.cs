using System.Collections.Generic;

namespace Invokable.Configuration.Dialogs;

/// <summary>The outcome of one entry submission; either the persisted configuration or the field errors of the entry.</summary>
/// <param name="ConfigJson">The persisted configuration of the entry, or <see langword="null"/> when the validation failed.</param>
/// <param name="FieldErrors">The field errors keyed by field key (already prefixed with the entry path), or <see langword="null"/>.</param>
public sealed record TriggerEntrySubmission(string? ConfigJson, IReadOnlyDictionary<string, string>? FieldErrors);
