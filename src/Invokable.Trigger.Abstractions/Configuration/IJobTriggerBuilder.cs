using Invokable.Trigger;
using Invokable.TriggerFilter;
using System;

namespace Invokable.Configuration;

/// <summary>Configures one trigger of a job: the trigger methods of the trigger packages and the filter methods both chain on this builder, so everything belongs to the same trigger.</summary>
public interface IJobTriggerBuilder
{
    /// <summary>Declares the trigger of this scope; the plumbing of the trigger extensions.</summary>
    /// <param name="triggerType">The type implementing <see cref="ITrigger"/>.</param>
    /// <param name="optionsType">The type of the options the trigger receives through its constructor, or <see langword="null"/> when it takes no configuration.</param>
    /// <param name="configJson">The JSON configuration of the options, or <see langword="null"/>.</param>
    /// <returns>The same builder, allowing further declarations to be chained.</returns>
    /// <exception cref="InvalidOperationException">Thrown when this scope already declares a trigger; another trigger belongs into its own job builder <c>Trigger</c> call.</exception>
    IJobTriggerBuilder AddTrigger(Type triggerType, Type? optionsType = null, string? configJson = null);

    /// <summary>Adds a filter to the trigger of this scope; the plumbing of the filter extensions.</summary>
    /// <param name="filterType">The type implementing <see cref="ITriggerFilter"/>.</param>
    /// <param name="optionsType">The type of the options the filter receives through its constructor, or <see langword="null"/> when it takes no configuration.</param>
    /// <param name="configJson">The JSON configuration of the options, or <see langword="null"/>.</param>
    /// <returns>The same builder, allowing further filters to be chained.</returns>
    IJobTriggerBuilder AddFilter(Type filterType, Type? optionsType = null, string? configJson = null);
}
