using Invokable.Configuration;
using System;

namespace Invokable.Trigger.Configuration;

/// <summary>Attaches the trigger configuration to a job description builder.</summary>
public static class JobDescriptionBuilderExtensions
{
    /// <summary>Attaches the trigger configuration to the job; the callback declares the triggers and their filters.</summary>
    /// <param name="builder">The job description builder receiving the trigger configuration.</param>
    /// <param name="configure">The callback declaring the triggers on the triggers builder.</param>
    /// <returns>The same builder, allowing additional registrations to be chained.</returns>
    /// <remarks>The configuration is attached as a job feature and is therefore persisted with Invokable.Storages enabled. Without the trigger engine registered through <c>AddTriggers</c>, the configuration is inert.</remarks>
    public static IJobDescriptionBuilder Triggers(this IJobDescriptionBuilder builder, Action<IJobTriggersBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configure);

        var triggers = new JobTriggersBuilder();
        configure(triggers);
        return builder.AddFeature(new TriggersFeature(triggers.Build()));
    }
}
