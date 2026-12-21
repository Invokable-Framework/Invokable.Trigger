using System.Collections.Generic;

namespace Invokable.Trigger.Configuration;

/// <summary>The trigger configuration of a job; attached through the <c>Triggers</c> builder extension and persisted as a job feature.</summary>
/// <param name="Triggers">The trigger definitions of the job in declaration order.</param>
public sealed record TriggersFeature(IReadOnlyList<TriggerDefinition> Triggers);
