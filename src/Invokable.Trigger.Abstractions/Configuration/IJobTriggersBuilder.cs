using System;

namespace Invokable.Trigger.Configuration;

/// <summary>Collects the triggers of a job during configuration; each <see cref="Trigger"/> call scopes one trigger with its filters.</summary>
public interface IJobTriggersBuilder
{
    /// <summary>Adds one trigger to the job; the callback declares the trigger and its filters on the trigger-scoped builder.</summary>
    /// <param name="configure">The callback configuring the trigger-scoped builder.</param>
    /// <returns>The same builder, allowing additional triggers to be chained.</returns>
    IJobTriggersBuilder Trigger(Action<IJobTriggerBuilder> configure);
}
