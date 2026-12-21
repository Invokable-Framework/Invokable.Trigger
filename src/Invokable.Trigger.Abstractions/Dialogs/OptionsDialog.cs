using Invokable.Trigger.Configuration;
using Invokable.WebService.UI.Builder;
using Invokable.Filter;
using Invokable.Trigger.Dialogs;
using Invokable.WebService.UI.Descriptors;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Invokable.Trigger.Dialogs;

/// <summary>The base of the trigger and filter dialogs: the fields describe the options, and the persisted configuration is the serialized options.</summary>
/// <typeparam name="TOptions">The options type; it must be JSON-serializable.</typeparam>
/// <remarks>Load and submit are mechanical — the configuration deserializes into the options, the validation runs, and the options serialize back. A dialog declares its fields and, if needed, validation. The concrete bases (<see cref="TriggerDialog{TOptions}"/>, <see cref="TriggerFilterDialog{TOptions}"/>) declare the interface of their kind.</remarks>
public abstract class OptionsDialog<TOptions>
    where TOptions : class
{
    /// <inheritdoc />
    public Type OptionsType => typeof(TOptions);

    /// <inheritdoc />
    public abstract string Title { get; }

    /// <summary>Describes one configured entry for the heading, for example "Interval — 00:05:00".</summary>
    /// <param name="options">The options of the entry.</param>
    public abstract string Describe(TOptions options);

    /// <inheritdoc />
    public string Describe(object options) => Describe((TOptions)options);

    /// <inheritdoc />
    public abstract object CreateDefault();

    /// <summary>Builds the fields of one entry; the values type of the builder is the options type.</summary>
    /// <param name="dialog">The builder receiving the fields.</param>
    protected abstract void Build(DialogBuilder<TOptions> dialog);

    /// <summary>Validates the deserialized options; add errors keyed by their field key — the base prefixes them with the entry path.</summary>
    /// <param name="options">The deserialized options.</param>
    /// <param name="errors">The dictionary receiving the validation errors.</param>
    protected virtual void Validate(TOptions options, IDictionary<string, string> errors)
    {
    }

    /// <inheritdoc />
    public IReadOnlyList<FieldDescriptor> BuildFields(string keyPrefix)
    {
        var builder = new DialogBuilder<TOptions>();
        Build(builder);
        var fields = builder.BuildFields();

        if (string.IsNullOrEmpty(keyPrefix))
        {
            return fields;
        }

        return fields.Select(field => field with { Key = keyPrefix + "." + field.Key }).ToArray();
    }

    /// <inheritdoc />
    public object? LoadEntry(string? configJson)
    {
        if (string.IsNullOrWhiteSpace(configJson))
        {
            return CreateDefault();
        }

        try
        {
            return JsonSerializer.Deserialize<TOptions>(configJson, TriggerJsonOptions.SerializerOptions) ?? CreateDefault();
        }
        catch (JsonException)
        {
            // A configuration that cannot be read falls back to the defaults; the user re-saves and repairs it.
            return CreateDefault();
        }
    }

    /// <inheritdoc />
    public TriggerEntrySubmission SubmitEntry(string keyPrefix, JsonObject? fields)
    {
        TOptions? options;
        try
        {
            options = fields is null ? null : fields.Deserialize<TOptions>(TriggerJsonOptions.SerializerOptions);
        }
        catch (JsonException exception)
        {
            return new TriggerEntrySubmission(null, new Dictionary<string, string>
            {
                [Prefix(keyPrefix, string.Empty)] = $"The configuration could not be read: {exception.Message}"
            });
        }

        if (options is null)
        {
            return new TriggerEntrySubmission(null, new Dictionary<string, string>
            {
                [Prefix(keyPrefix, string.Empty)] = "The configuration is empty."
            });
        }

        var errors = new Dictionary<string, string>();
        Validate(options, errors);
        if (errors.Count > 0)
        {
            return new TriggerEntrySubmission(null, errors.ToDictionary(error => Prefix(keyPrefix, error.Key), error => error.Value));
        }

        return new TriggerEntrySubmission(JsonSerializer.Serialize(options, TriggerJsonOptions.SerializerOptions), null);
    }

    private static string Prefix(string keyPrefix, string key)
    {
        if (string.IsNullOrEmpty(keyPrefix))
        {
            return key;
        }

        return string.IsNullOrEmpty(key) ? keyPrefix : keyPrefix + "." + key;
    }
}
