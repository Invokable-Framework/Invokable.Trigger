using Invokable.Configuration;
using System;

namespace Invokable.Trigger.Configuration;

/// <summary>Registers the trigger engine on an <see cref="IInvokableConfigurationBuilder"/>.</summary>
public static class InvokableConfigurationBuilderExtensions
{
    /// <summary>Registers the trigger engine and its services; the <c>Triggers</c> job configuration feeds them.</summary>
    /// <param name="builder">The Invokable configuration builder receiving the trigger engine.</param>
    /// <param name="configure">An optional callback that configures the options of the engine.</param>
    /// <returns>The same builder, allowing additional registrations to be chained.</returns>
    /// <remarks>The trigger module opts in to the module auto-discovery, so this call is optional — <c>AddInvokable</c> discovers and applies it. The explicit call remains for clarity or to configure the engine options. A module type is applied at most once; a repeated registration is ignored.</remarks>
    public static IInvokableConfigurationBuilder AddTriggers(this IInvokableConfigurationBuilder builder, Action<TriggerOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddInvokableModule<TriggerModule>(module => configure?.Invoke(module.Options));
    }
}
