using System.Collections.Generic;

namespace Invokable.Trigger.Configuration;

/// <summary>One trigger definition of a job; the persisted form of the DSL configuration.</summary>
/// <param name="TriggerType">The full name of the trigger type.</param>
/// <param name="OptionsType">The full name of the options type, or <see langword="null"/> when the trigger takes no configuration.</param>
/// <param name="ConfigJson">The JSON configuration of the options, or <see langword="null"/> when the trigger takes no configuration.</param>
/// <param name="Filters">The filter definitions of the trigger in declaration order.</param>
public sealed record TriggerDefinition(string TriggerType, string? OptionsType, string? ConfigJson, IReadOnlyList<TriggerFilterDefinition> Filters);
