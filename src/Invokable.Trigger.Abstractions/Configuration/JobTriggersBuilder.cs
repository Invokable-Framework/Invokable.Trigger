using System;
using System.Collections.Generic;

namespace Invokable.Trigger.Configuration;

/// <summary>Collects the trigger definitions of a job; each <see cref="Trigger"/> call materializes one definition.</summary>
public sealed class JobTriggersBuilder : IJobTriggersBuilder
{
    private readonly List<TriggerDefinition> triggers = new List<TriggerDefinition>();

    /// <inheritdoc />
    public IJobTriggersBuilder Trigger(Action<IJobTriggerBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        var scope = new JobTriggerBuilder();
        configure(scope);
        triggers.Add(scope.Build());
        return this;
    }

    /// <summary>Builds the trigger definitions in declaration order.</summary>
    /// <returns>The definitions of the job.</returns>
    internal IReadOnlyList<TriggerDefinition> Build()
    {
        return triggers.ToArray();
    }
}
