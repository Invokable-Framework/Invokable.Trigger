namespace Invokable.Trigger.Configuration;

/// <summary>One filter definition of a trigger; the persisted form of the DSL configuration.</summary>
/// <param name="FilterType">The full name of the filter type.</param>
/// <param name="OptionsType">The full name of the options type, or <see langword="null"/> when the filter takes no configuration.</param>
/// <param name="ConfigJson">The JSON configuration of the options, or <see langword="null"/> when the filter takes no configuration.</param>
public sealed record TriggerFilterDefinition(string FilterType, string? OptionsType, string? ConfigJson);
