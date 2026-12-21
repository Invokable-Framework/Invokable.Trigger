using Invokable.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Invokable.Trigger.Configuration;

/// <summary>Attaches the trigger configuration to a job description builder.</summary>
public static class JobDescriptionBuilderExtensions
{
    /// <summary>Adds one trigger to the job; the callback declares the trigger and its filters on the trigger-scoped builder.</summary>
    /// <param name="builder">The job description builder receiving the trigger.</param>
    /// <param name="configure">The callback declaring the trigger on the trigger-scoped builder.</param>
    /// <returns>The same builder, allowing additional triggers to be chained.</returns>
    /// <remarks>Several <see cref="Trigger"/> calls accumulate into one trigger feature of the job. The configuration is attached as a job feature and is therefore persisted with Invokable.Storages enabled. Without the trigger engine registered through <c>AddTriggers</c>, the configuration is inert.</remarks>
    public static IJobDescriptionBuilder Trigger(this IJobDescriptionBuilder builder, Action<IJobTriggerBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configure);

        var scope = new JobTriggerBuilder();
        configure(scope);
        var definition = scope.Build();

        builder.GetFeature<TriggersFeature>(out var existing);
        var triggers = existing?.Triggers.ToList() ?? new List<TriggerDefinition>();
        triggers.Add(definition);
        return builder.AddFeature(new TriggersFeature(triggers));
    }
}
