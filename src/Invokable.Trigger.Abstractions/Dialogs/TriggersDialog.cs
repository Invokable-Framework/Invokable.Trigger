using Invokable.Configuration;
using Invokable.Service;
using Invokable.Storages;
using Invokable.Trigger.Configuration;
using Invokable.Trigger.Service;
using Invokable.WebService.UI;
using Invokable.WebService.UI.Builder;
using Invokable.Filter;
using Invokable.WebService.UI.Descriptors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger.Dialogs;

/// <summary>The built-in dialog that edits the trigger configuration of a job: one entry per configured trigger with its filter fields, plus the add-picker.</summary>
/// <remarks>Structural changes (adding and removing entries) restructure the submitted values in place and re-render — they apply when the dialog is saved. The save persists the feature and applies the registrations immediately.</remarks>
public sealed class TriggersDialog : JobDialog<TriggersValues>
{
    private const string FiltersFieldName = "filters";
    private const string ConfigFieldName = "config";

    private readonly IJobFeatureService featureService;
    private readonly IJobFeatureStore? featureStore;
    private readonly TriggerRegistrationService registrationService;
    private readonly IReadOnlyList<ITriggerDialog> triggerDialogs;
    private readonly IReadOnlyList<ITriggerFilterDialog> filterDialogs;
    private readonly ILogger<TriggersDialog> logger;

    /// <summary>Creates the triggers dialog.</summary>
    /// <param name="featureService">Reads the persisted trigger feature of the job.</param>
    /// <param name="triggerDialogs">The registered trigger dialogs; they provide the fields of their trigger type.</param>
    /// <param name="filterDialogs">The registered filter dialogs; they provide the fields of their filter type.</param>
    /// <param name="registrationService">Applies the feature to the runtime registries.</param>
    /// <param name="featureStore">Persists the feature; without a store the changes apply to the running application only.</param>
    /// <param name="logger">An optional logger.</param>
    public TriggersDialog(IJobFeatureService featureService, IEnumerable<ITriggerDialog> triggerDialogs, IEnumerable<ITriggerFilterDialog> filterDialogs, TriggerRegistrationService registrationService, IJobFeatureStore? featureStore = null, ILogger<TriggersDialog>? logger = null)
    {
        this.featureService = featureService ?? throw new ArgumentNullException(nameof(featureService));
        this.triggerDialogs = triggerDialogs?.ToArray() ?? throw new ArgumentNullException(nameof(triggerDialogs));
        this.filterDialogs = filterDialogs?.ToArray() ?? throw new ArgumentNullException(nameof(filterDialogs));
        this.registrationService = registrationService ?? throw new ArgumentNullException(nameof(registrationService));
        this.featureStore = featureStore;
        this.logger = logger ?? NullLogger<TriggersDialog>.Instance;
    }

    /// <inheritdoc />
    public override string Group => "Triggers";

    /// <inheritdoc />
    public override string Title => "Triggers";

    /// <inheritdoc />
    public override async Task<TriggersValues?> LoadAsync(DialogContext context, CancellationToken cancellationToken = default)
    {
        var feature = await featureService.GetFeatureAsync<TriggersFeature>(context.JobId!, cancellationToken);
        var entries = feature?.Triggers.Select(CreateEntry).ToList() ?? new List<TriggerEntryValues>();
        return new TriggersValues(entries);
    }

    /// <inheritdoc />
    protected override void Build(DialogBuilder<TriggersValues> dialog, TriggersValues? values, DialogContext context)
    {
        var entries = values?.Triggers ?? new List<TriggerEntryValues>();

        for (var index = 0; index < entries.Count; index++)
        {
            var entry = entries[index];
            var prefix = $"triggers[{index}]";
            var triggerDialog = FindTriggerDialog(entry.TriggerType);
            var fields = new List<FieldDescriptor>();

            if (triggerDialog is not null)
            {
                fields.AddRange(triggerDialog.BuildFields(prefix));
            }
            else
            {
                // The JSON fallback: the raw configuration as a JSON field.
                fields.Add(new FieldDescriptor(prefix + "." + ConfigFieldName, "Configuration (JSON)", FieldKind.Json, Help: "The raw configuration of the trigger; the trigger type provides no dialog."));
            }

            dialog.Section(DescribeTrigger(entry, triggerDialog), fields, new[] { new ActionDescriptor("remove-" + index, "Remove") });

            if (entry.Fields is not null && entry.Fields.TryGetValue(FiltersFieldName, out var filtersElement) && filtersElement.ValueKind == JsonValueKind.Array)
            {
                var filterIndex = 0;
                foreach (var filterElement in filtersElement.EnumerateArray())
                {
                    AppendFilterBlock(dialog, prefix, index, filterIndex, filterElement);
                    filterIndex++;
                }
            }
        }

        var addFields = new List<FieldDescriptor>
        {
            new("addType", "Trigger type", FieldKind.Select, Required: true, Options: triggerDialogs.Select(item => new SelectOption(item.TriggerType.FullName!, item.Title)).ToArray())
        };
        dialog.Section("Add a trigger", addFields, new[] { new ActionDescriptor("add", "Add trigger") });
    }

    /// <inheritdoc />
    public override async Task<DialogResult> SubmitAsync(DialogContext context, TriggersValues values, CancellationToken cancellationToken = default)
    {
        var definitions = new List<TriggerDefinition>();
        var errors = new Dictionary<string, string>();

        for (var index = 0; index < values.Triggers.Count; index++)
        {
            var entry = values.Triggers[index];
            var prefix = $"triggers[{index}]";
            var triggerDialog = FindTriggerDialog(entry.TriggerType);

            string? configJson;
            string? optionsType;
            if (triggerDialog is not null)
            {
                var submission = triggerDialog.SubmitEntry(prefix, FieldsJsonObject(entry));
                if (submission.FieldErrors is not null)
                {
                    foreach (var error in submission.FieldErrors)
                    {
                        errors[error.Key] = error.Value;
                    }

                    continue;
                }

                configJson = submission.ConfigJson;
                optionsType = triggerDialog.OptionsType.FullName;
            }
            else
            {
                // The JSON fallback: the configuration field carries the raw configuration.
                configJson = ExtractFallbackConfig(entry);
                optionsType = entry.OptionsType;
            }

            var filters = ReadFilters(entry, prefix, errors);
            if (errors.Count == 0)
            {
                definitions.Add(new TriggerDefinition(entry.TriggerType, optionsType, configJson, filters));
            }
        }

        if (errors.Count > 0)
        {
            return DialogResult.FieldErrors(errors);
        }

        var feature = new TriggersFeature(definitions);

        // The feature service serves the in-memory descriptions; the dialog updates the description
        // (the same place the startup restore writes to) and persists the feature as the durable archive.
        foreach (var collection in context.Services.GetServices<JobDescriptionCollection>())
        {
            var description = collection.Find(context.JobId!);
            if (description is not null)
            {
                description.Features[typeof(TriggersFeature)] = feature;
            }
        }

        if (featureStore is not null)
        {
            await featureStore.UpsertForJobAsync(context.JobId!, typeof(TriggersFeature).FullName!, JsonSerializer.Serialize(feature, TriggerJsonOptions.SerializerOptions), cancellationToken);
        }

        registrationService.Apply(context.Services, context.JobId!, feature);

        return DialogResult.Success(featureStore is not null
            ? "The triggers were updated; the configuration survives restarts."
            : "The triggers were updated for this run; no storage is configured, so they do not survive restarts.");
    }

    /// <inheritdoc />
    public override Task<DialogResult> ActionAsync(DialogContext context, string action, TriggersValues values, CancellationToken cancellationToken = default)
    {
        if (action == "add")
        {
            var dialog = FindTriggerDialog(values.AddType);
            if (dialog is null)
            {
                return Task.FromResult(DialogResult.Failure($"The trigger type '{values.AddType}' is not available."));
            }

            values.Triggers.Add(new TriggerEntryValues { TriggerType = dialog.TriggerType.FullName!, OptionsType = dialog.OptionsType.FullName });
            return Task.FromResult(DialogResult.Success($"The {dialog.Title} trigger was added; configure it and save."));
        }

        if (action.StartsWith("remove-", StringComparison.Ordinal))
        {
            var index = int.Parse(action["remove-".Length..], CultureInfo.InvariantCulture);
            if (index < 0 || index >= values.Triggers.Count)
            {
                return Task.FromResult(DialogResult.Failure("The entry no longer exists; reload the dialog."));
            }

            values.Triggers.RemoveAt(index);
            return Task.FromResult(DialogResult.Success("The trigger was removed; save to apply."));
        }

        if (action.StartsWith("remove-filter-", StringComparison.Ordinal))
        {
            return Task.FromResult(RemoveFilter(action, values));
        }

        return Task.FromResult(DialogResult.Failure($"The dialog does not define the action '{action}'."));
    }

    private DialogResult RemoveFilter(string action, TriggersValues values)
    {
        var parts = action["remove-filter-".Length..].Split('-');
        if (parts.Length != 2
            || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var entryIndex)
            || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var filterIndex))
        {
            return DialogResult.Failure($"The dialog does not define the action '{action}'.");
        }

        if (entryIndex < 0 || entryIndex >= values.Triggers.Count)
        {
            return DialogResult.Failure("The entry no longer exists; reload the dialog.");
        }

        var entry = values.Triggers[entryIndex];
        if (entry.Fields is null || !entry.Fields.TryGetValue(FiltersFieldName, out var filtersElement) || filtersElement.ValueKind != JsonValueKind.Array)
        {
            return DialogResult.Failure("The filter no longer exists; reload the dialog.");
        }

        var filters = filtersElement.EnumerateArray().ToList();
        if (filterIndex < 0 || filterIndex >= filters.Count)
        {
            return DialogResult.Failure("The filter no longer exists; reload the dialog.");
        }

        filters.RemoveAt(filterIndex);
        entry.Fields[FiltersFieldName] = JsonSerializer.SerializeToElement(filters);
        return DialogResult.Success("The filter was removed; save to apply.");
    }

    private TriggerEntryValues CreateEntry(TriggerDefinition definition)
    {
        var fields = new Dictionary<string, JsonElement>();

        var triggerDialog = FindTriggerDialog(definition.TriggerType);
        if (triggerDialog is not null)
        {
            var options = triggerDialog.LoadEntry(definition.ConfigJson);
            if (options is not null)
            {
                var element = JsonSerializer.SerializeToElement(options, options.GetType(), TriggerJsonOptions.SerializerOptions);
                if (element.ValueKind == JsonValueKind.Object)
                {
                    foreach (var property in element.EnumerateObject())
                    {
                        fields[property.Name] = property.Value.Clone();
                    }
                }
            }
        }
        else if (definition.ConfigJson is not null)
        {
            // The JSON fallback: the parsed configuration becomes the value of the config field.
            fields[ConfigFieldName] = JsonSerializer.SerializeToElement(ParseOrWrap(definition.ConfigJson));
        }

        if (definition.Filters.Count > 0)
        {
            var filters = new List<JsonNode?>();
            foreach (var filterDefinition in definition.Filters)
            {
                var filterDialog = FindFilterDialog(filterDefinition.FilterType);
                var filterEntry = new JsonObject
                {
                    ["filterType"] = filterDefinition.FilterType,
                    ["optionsType"] = filterDefinition.OptionsType
                };

                if (filterDialog is not null)
                {
                    var filterOptions = filterDialog.LoadEntry(filterDefinition.ConfigJson);
                    if (filterOptions is not null)
                    {
                        var filterElement = JsonSerializer.SerializeToElement(filterOptions, filterOptions.GetType(), TriggerJsonOptions.SerializerOptions);
                        if (filterElement.ValueKind == JsonValueKind.Object)
                        {
                            foreach (var property in filterElement.EnumerateObject())
                            {
                                filterEntry[property.Name] = ToNode(property.Value);
                            }
                        }
                    }
                }
                else if (filterDefinition.ConfigJson is not null)
                {
                    filterEntry[ConfigFieldName] = ParseOrWrap(filterDefinition.ConfigJson);
                }

                filters.Add(filterEntry);
            }

            fields[FiltersFieldName] = JsonSerializer.SerializeToElement(filters);
        }

        return new TriggerEntryValues { TriggerType = definition.TriggerType, OptionsType = definition.OptionsType, Fields = fields };
    }

    private void AppendFilterBlock(DialogBuilder<TriggersValues> dialog, string prefix, int entryIndex, int filterIndex, JsonElement filterElement)
    {
        var filterPrefix = $"{prefix}.filters[{filterIndex}]";
        var filterType = filterElement.TryGetProperty("filterType", out var filterTypeElement) ? filterTypeElement.GetString() : null;
        var filterDialog = filterType is null ? null : FindFilterDialog(filterType);
        var fields = new List<FieldDescriptor>();
        var title = ShortName(filterType);

        if (filterDialog is not null)
        {
            fields.AddRange(filterDialog.BuildFields(filterPrefix));
            title = DescribeFilter(filterDialog, filterElement);
        }
        else
        {
            fields.Add(new FieldDescriptor(filterPrefix + "." + ConfigFieldName, "Configuration (JSON)", FieldKind.Json, Help: "The raw configuration of the filter; the filter type provides no dialog."));
        }

        dialog.Section(title, fields, new[] { new ActionDescriptor($"remove-filter-{entryIndex}-{filterIndex}", "Remove") });
    }

    private List<TriggerFilterDefinition> ReadFilters(TriggerEntryValues entry, string prefix, Dictionary<string, string> errors)
    {
        var definitions = new List<TriggerFilterDefinition>();

        if (entry.Fields is null || !entry.Fields.TryGetValue(FiltersFieldName, out var filtersElement) || filtersElement.ValueKind != JsonValueKind.Array)
        {
            return definitions;
        }

        var filterIndex = 0;
        foreach (var filterElement in filtersElement.EnumerateArray())
        {
            var filterPrefix = $"{prefix}.filters[{filterIndex}]";
            var filterType = filterElement.TryGetProperty("filterType", out var filterTypeElement) ? filterTypeElement.GetString() : null;
            var filterDialog = filterType is null ? null : FindFilterDialog(filterType);

            if (filterDialog is null)
            {
                // The JSON fallback: the configuration field carries the raw configuration.
                var configJson = filterElement.TryGetProperty(ConfigFieldName, out var configElement) ? configElement.GetRawText() : null;
                var optionsType = filterElement.TryGetProperty("optionsType", out var optionsTypeElement) ? optionsTypeElement.GetString() : null;
                definitions.Add(new TriggerFilterDefinition(filterType ?? string.Empty, optionsType, configJson));
                filterIndex++;
                continue;
            }

            var filterFields = new JsonObject();
            if (filterElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in filterElement.EnumerateObject())
                {
                    if (property.Name is "filterType" or "optionsType")
                    {
                        continue;
                    }

                    filterFields[property.Name] = ToNode(property.Value);
                }
            }

            var submission = filterDialog.SubmitEntry(filterPrefix, filterFields);
            if (submission.FieldErrors is not null)
            {
                foreach (var error in submission.FieldErrors)
                {
                    errors[error.Key] = error.Value;
                }
            }
            else
            {
                definitions.Add(new TriggerFilterDefinition(filterType!, filterDialog.OptionsType.FullName!, submission.ConfigJson));
            }

            filterIndex++;
        }

        return definitions;
    }

    private ITriggerDialog? FindTriggerDialog(string? triggerType)
    {
        return triggerDialogs.FirstOrDefault(dialog => string.Equals(dialog.TriggerType.FullName, triggerType, StringComparison.Ordinal));
    }

    private ITriggerFilterDialog? FindFilterDialog(string? filterType)
    {
        return filterDialogs.FirstOrDefault(dialog => string.Equals(dialog.FilterType.FullName, filterType, StringComparison.Ordinal));
    }

    private static JsonObject? FieldsJsonObject(TriggerEntryValues entry)
    {
        if (entry.Fields is null)
        {
            return null;
        }

        var fields = new JsonObject();
        foreach (var pair in entry.Fields)
        {
            if (pair.Key == FiltersFieldName)
            {
                continue;
            }

            fields[pair.Key] = ToNode(pair.Value);
        }

        return fields;
    }

    private static JsonNode? ToNode(JsonElement element)
    {
        return JsonSerializer.SerializeToNode(element);
    }

    private static string? ExtractFallbackConfig(TriggerEntryValues entry)
    {
        if (entry.Fields is null || !entry.Fields.TryGetValue(ConfigFieldName, out var config))
        {
            return null;
        }

        return config.ValueKind == JsonValueKind.String ? config.GetString() : config.GetRawText();
    }

    private string DescribeTrigger(TriggerEntryValues entry, ITriggerDialog? dialog)
    {
        if (dialog is null)
        {
            return ShortName(entry.TriggerType);
        }

        try
        {
            var options = OptionsFromFields(dialog.OptionsType, entry.Fields);
            return options is null ? dialog.Title : dialog.Describe(options);
        }
        catch (Exception exception)
        {
            // A heading must not fail the dialog opening.
            logger.LogDebug(exception, "Describing a trigger of the triggers dialog failed; the title is used.");
            return dialog.Title;
        }
    }

    private string DescribeFilter(ITriggerFilterDialog dialog, JsonElement filterElement)
    {
        try
        {
            var fields = new JsonObject();
            if (filterElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in filterElement.EnumerateObject())
                {
                    if (property.Name is "filterType" or "optionsType" or ConfigFieldName)
                    {
                        continue;
                    }

                    fields[property.Name] = ToNode(property.Value);
                }
            }

            var options = fields.Deserialize(dialog.OptionsType, TriggerJsonOptions.SerializerOptions);
            return options is null ? dialog.Title : dialog.Describe(options);
        }
        catch (Exception exception)
        {
            // A heading must not fail the dialog opening.
            logger.LogDebug(exception, "Describing a filter of the triggers dialog failed; the title is used.");
            return dialog.Title;
        }
    }

    private static object? OptionsFromFields(Type optionsType, IDictionary<string, JsonElement>? fields)
    {
        if (fields is null)
        {
            return null;
        }

        var jsonObject = new JsonObject();
        foreach (var pair in fields)
        {
            if (pair.Key is FiltersFieldName or ConfigFieldName)
            {
                continue;
            }

            jsonObject[pair.Key] = ToNode(pair.Value);
        }

        return jsonObject.Deserialize(optionsType, TriggerJsonOptions.SerializerOptions);
    }

    private static JsonNode? ParseOrWrap(string configJson)
    {
        try
        {
            return JsonNode.Parse(configJson);
        }
        catch (JsonException)
        {
            return JsonValue.Create(configJson);
        }
    }

    private static string ShortName(string? typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName))
        {
            return "Unknown";
        }

        var separator = typeName.LastIndexOf('.');
        return separator >= 0 ? typeName[(separator + 1)..] : typeName;
    }
}
