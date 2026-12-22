using Invokable.WebService.UI.Descriptors;
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Invokable.Configuration.Dialogs;

/// <summary>Provides the configuration dialog of one trigger type; the fields describe the options of the trigger.</summary>
public interface ITriggerDialog
{
    /// <summary>Gets the trigger type the dialog configures.</summary>
    Type TriggerType { get; }

    /// <summary>Gets the type of the options the dialog edits.</summary>
    Type OptionsType { get; }

    /// <summary>Gets the title of the dialog, for example the label in the add-trigger picker.</summary>
    string Title { get; }

    /// <summary>Describes one configured trigger for the entry heading, for example "Interval — 00:05:00".</summary>
    /// <param name="options">The options of the trigger.</param>
    string Describe(object options);

    /// <summary>Creates the default options of a new, empty entry.</summary>
    object CreateDefault();

    /// <summary>Builds the fields of one trigger; the keys are prefixed with the supplied path so they address the entry in the values tree.</summary>
    /// <param name="keyPrefix">The path of the entry in the values tree, for example "triggers[0]".</param>
    /// <returns>The field descriptors of the entry.</returns>
    IReadOnlyList<FieldDescriptor> BuildFields(string keyPrefix);

    /// <summary>Loads the options of a configured trigger from its persisted configuration.</summary>
    /// <param name="configJson">The persisted configuration, or <see langword="null"/> when none exists.</param>
    /// <returns>The options for the entry fields.</returns>
    object? LoadEntry(string? configJson);

    /// <summary>Validates the submitted entry fields and returns the persisted configuration.</summary>
    /// <param name="keyPrefix">The path of the entry in the values tree; field errors are keyed with it.</param>
    /// <param name="fields">The submitted fields of the entry.</param>
    /// <returns>The configuration, or the field errors of the entry.</returns>
    TriggerEntrySubmission SubmitEntry(string keyPrefix, JsonObject? fields);
}
