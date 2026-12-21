using Invokable.Configuration;
using Invokable.Trigger.Service;
using System;

namespace Invokable.Trigger.Dialogs;

/// <summary>Registers the configuration dialogs of the standard triggers and filters.</summary>
public static class StandardTriggerDialogsExtensions
{
    /// <summary>Registers the configuration dialogs of the standard triggers and filters; the triggers dialog renders them as the entry forms.</summary>
    /// <param name="builder">The Invokable configuration builder receiving the dialogs.</param>
    /// <returns>The same builder, allowing additional registrations to be chained.</returns>
    /// <remarks>The standard dialogs live in this package because they name their trigger and filter types; triggers of extension authors register their dialogs through dependency injection. The targeted services of the standard triggers and filters are registered as well — the programmatic counterpart to the dialogs. The module opts in to the module auto-discovery, so this call is optional; the explicit call remains for clarity.</remarks>
    public static IInvokableConfigurationBuilder AddStandardTriggerDialogs(this IInvokableConfigurationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder
            .AddInvokableModule<StandardTriggerServicesModule>()
            .AddInvokableModule<StandardTriggerDialogsModule>();
    }
}
