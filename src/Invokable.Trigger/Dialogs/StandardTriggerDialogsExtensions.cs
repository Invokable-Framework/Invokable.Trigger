using Invokable.Configuration;
using System;

namespace Invokable.Trigger.Dialogs;

/// <summary>Registers the configuration dialogs of the standard triggers and filters.</summary>
public static class StandardTriggerDialogsExtensions
{
    /// <summary>Registers the configuration dialogs of the standard triggers and filters; the triggers dialog renders them as the entry forms.</summary>
    /// <param name="builder">The Invokable configuration builder receiving the dialogs.</param>
    /// <returns>The same builder, allowing additional registrations to be chained.</returns>
    /// <remarks>Call it next to <c>AddTriggers</c>. The standard dialogs live in this package because they name their trigger and filter types; triggers of extension authors register their dialogs through dependency injection.</remarks>
    public static IInvokableConfigurationBuilder AddStandardTriggerDialogs(this IInvokableConfigurationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddInvokableModule<StandardTriggerDialogsModule>();
    }
}
