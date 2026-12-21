using System;
using System.Collections.Generic;

namespace Invokable.Trigger.Configuration;

/// <summary>The trigger-scoped builder of one <see cref="IJobTriggersBuilder.Trigger"/> call; the trigger and its filters are collected here.</summary>
public sealed class JobTriggerBuilder : IJobTriggerBuilder
{
    private readonly List<TriggerFilterDefinition> filters = new List<TriggerFilterDefinition>();
    private Type? triggerType;
    private Type? optionsType;
    private string? configJson;

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">Thrown when this scope already declares a trigger.</exception>
    public IJobTriggerBuilder AddTrigger(Type triggerType, Type? optionsType = null, string? configJson = null)
    {
        ArgumentNullException.ThrowIfNull(triggerType);

        if (this.triggerType is not null)
        {
            throw new InvalidOperationException($"The trigger '{this.triggerType.FullName}' is already declared; declare another trigger in its own Trigger scope.");
        }

        this.triggerType = triggerType;
        this.optionsType = optionsType;
        this.configJson = configJson;
        return this;
    }

    /// <inheritdoc />
    public IJobTriggerBuilder AddFilter(Type filterType, Type? optionsType = null, string? configJson = null)
    {
        ArgumentNullException.ThrowIfNull(filterType);

        filters.Add(new TriggerFilterDefinition(filterType.FullName!, optionsType?.FullName, configJson));
        return this;
    }

    /// <summary>Builds the definition of the trigger.</summary>
    /// <returns>The definition of the trigger with its filters in declaration order.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the scope did not declare a trigger.</exception>
    internal TriggerDefinition Build()
    {
        if (triggerType is null)
        {
            throw new InvalidOperationException("The trigger configuration did not declare a trigger.");
        }

        return new TriggerDefinition(triggerType.FullName!, optionsType?.FullName, configJson, filters.ToArray());
    }
}
