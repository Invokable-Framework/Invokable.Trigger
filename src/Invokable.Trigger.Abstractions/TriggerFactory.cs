using Invokable.Filter;
using Invokable.Trigger.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Text.Json;

namespace Invokable.Trigger;

/// <summary>Creates trigger and filter instances from their definitions; the options are deserialized and constructor-injected.</summary>
public static class TriggerFactory
{
    /// <summary>Creates the trigger instance of a definition.</summary>
    /// <param name="services">The service provider supplying the constructor dependencies of the trigger.</param>
    /// <param name="definition">The definition declaring the trigger type and its configuration.</param>
    /// <returns>The trigger instance.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the trigger type cannot be resolved, does not implement <see cref="ITrigger"/>, or its configuration cannot be read.</exception>
    public static ITrigger CreateTrigger(IServiceProvider services, TriggerDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(definition);

        var instance = CreateInstance(services, definition.TriggerType, definition.OptionsType, definition.ConfigJson);
        return instance as ITrigger
            ?? throw new InvalidOperationException($"The type '{definition.TriggerType}' does not implement {nameof(ITrigger)}.");
    }

    /// <summary>Creates the filter instance of a definition.</summary>
    /// <param name="services">The service provider supplying the constructor dependencies of the filter.</param>
    /// <param name="definition">The definition declaring the filter type and its configuration.</param>
    /// <returns>The filter instance.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the filter type cannot be resolved, does not implement <see cref="ITriggerFilter"/>, or its configuration cannot be read.</exception>
    public static ITriggerFilter CreateFilter(IServiceProvider services, TriggerFilterDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(definition);

        var instance = CreateInstance(services, definition.FilterType, definition.OptionsType, definition.ConfigJson);
        return instance as ITriggerFilter
            ?? throw new InvalidOperationException($"The type '{definition.FilterType}' does not implement {nameof(ITriggerFilter)}.");
    }

    private static object CreateInstance(IServiceProvider services, string typeName, string? optionsTypeName, string? configJson)
    {
        var type = ResolveType(typeName);

        if (optionsTypeName is null)
        {
            return ActivatorUtilities.CreateInstance(services, type);
        }

        object options;
        try
        {
            options = JsonSerializer.Deserialize(configJson ?? string.Empty, ResolveType(optionsTypeName), TriggerJsonOptions.SerializerOptions)
                ?? throw new InvalidOperationException($"The configuration of '{typeName}' could not be read as '{optionsTypeName}'.");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException($"The configuration of '{typeName}' could not be read as '{optionsTypeName}'.", exception);
        }

        return ActivatorUtilities.CreateInstance(services, type, options);
    }

    private static Type ResolveType(string typeName)
    {
        var type = Type.GetType(typeName, throwOnError: false);
        if (type is null)
        {
            // Type.GetType searches the calling assembly only; the trigger assembly is loaded but not necessarily searched.
            type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(typeName))
                .FirstOrDefault(candidate => candidate is not null);
        }

        return type
            ?? throw new InvalidOperationException($"The type '{typeName}' could not be resolved; the assembly declaring it must be referenced by the application.");
    }
}
