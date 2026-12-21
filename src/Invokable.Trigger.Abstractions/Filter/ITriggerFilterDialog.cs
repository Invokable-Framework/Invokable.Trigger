using Invokable.Trigger.Dialogs;
using Invokable.WebService.UI.Descriptors;
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Invokable.Filter;

/// <summary>Provides the configuration dialog of one filter type; the fields describe the options of the filter.</summary>
public interface ITriggerFilterDialog
{
    /// <summary>Gets the filter type the dialog configures.</summary>
    Type FilterType { get; }

    /// <summary>Gets the type of the options the dialog edits.</summary>
    Type OptionsType { get; }

    /// <summary>Gets the title of the dialog.</summary>
    string Title { get; }

    /// <summary>Describes one configured filter for the entry heading, for example "Time window — 10:00 – 12:00".</summary>
    /// <param name="options">The options of the filter.</param>
    string Describe(object options);

    /// <summary>Creates the default options of a new, empty entry.</summary>
    object CreateDefault();

    /// <summary>Builds the fields of one filter; the keys are prefixed with the supplied path so they address the entry in the values tree.</summary>
    /// <param name="keyPrefix">The path of the filter in the values tree, for example "triggers[0].filters[0]".</param>
    /// <returns>The field descriptors of the filter.</returns>
    IReadOnlyList<FieldDescriptor> BuildFields(string keyPrefix);

    /// <summary>Loads the options of a configured filter from its persisted configuration.</summary>
    /// <param name="configJson">The persisted configuration, or <see langword="null"/> when none exists.</param>
    /// <returns>The options for the entry fields.</returns>
    object? LoadEntry(string? configJson);

    /// <summary>Validates the submitted filter fields and returns the persisted configuration.</summary>
    /// <param name="keyPrefix">The path of the filter in the values tree; field errors are keyed with it.</param>
    /// <param name="fields">The submitted fields of the filter.</param>
    /// <returns>The configuration, or the field errors of the filter.</returns>
    TriggerEntrySubmission SubmitEntry(string keyPrefix, JsonObject? fields);
}
