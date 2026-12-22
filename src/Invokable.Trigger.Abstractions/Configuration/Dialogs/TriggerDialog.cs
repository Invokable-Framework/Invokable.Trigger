using System;

namespace Invokable.Configuration.Dialogs;

/// <summary>The configuration dialog of one trigger type; the fields describe the options of the trigger.</summary>
/// <typeparam name="TOptions">The options type of the trigger.</typeparam>
public abstract class TriggerDialog<TOptions> : OptionsDialog<TOptions>, ITriggerDialog
    where TOptions : class
{
    /// <summary>Gets the trigger type the dialog configures.</summary>
    public abstract Type TriggerType { get; }
}
