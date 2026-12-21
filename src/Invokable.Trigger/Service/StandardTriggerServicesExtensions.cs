using Invokable.Configuration;
using System;

namespace Invokable.Trigger.Service;

/// <summary>Registers the targeted services of the standard triggers and filters.</summary>
public static class StandardTriggerServicesExtensions
{
    /// <summary>Registers the targeted services of the standard triggers and filters; the programmatic way to read, create, update, and remove trigger and filter configurations.</summary>
    /// <param name="builder">The Invokable configuration builder receiving the services.</param>
    /// <returns>The same builder, allowing additional registrations to be chained.</returns>
    /// <remarks>The module opts in to the module auto-discovery, so this call is optional; the explicit call remains for clarity. Without the services the dialogs remain the only way to change configurations.</remarks>
    public static IInvokableConfigurationBuilder AddStandardTriggerServices(this IInvokableConfigurationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddInvokableModule<StandardTriggerServicesModule>();
    }
}
