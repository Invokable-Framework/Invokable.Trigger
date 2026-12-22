using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Invokable.Configuration.Dialogs;

/// <summary>One configured trigger in the values tree: the trigger type, its options as extension fields, and its filters.</summary>
/// <remarks>The options properties travel flat in the entry (camelCase) — the structured field keys of the dialog address them; unknown properties are captured as extension fields.</remarks>
public sealed class TriggerEntryValues
{
    /// <summary>Gets or sets the trigger type of the entry.</summary>
    [JsonPropertyName("triggerType")]
    public string TriggerType { get; set; } = string.Empty;

    /// <summary>Gets or sets the options type of the entry, or <see langword="null"/> when the trigger declares none.</summary>
    [JsonPropertyName("optionsType")]
    public string? OptionsType { get; set; }

    /// <summary>Gets or sets the fields of the entry; the options properties travel flat (camelCase) beside the discriminators.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? Fields { get; set; }
}
