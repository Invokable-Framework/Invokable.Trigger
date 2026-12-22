namespace Invokable.Trigger.Abstractions.Test;

/// <summary>The options of the test trigger; the factory binds them through the constructor.</summary>
/// <param name="Value">The configured value.</param>
public sealed record TestTriggerOptions(int Value);
