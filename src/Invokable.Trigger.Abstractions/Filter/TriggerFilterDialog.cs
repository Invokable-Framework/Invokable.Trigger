using Invokable.Trigger.Dialogs;
using System;

namespace Invokable.Filter;

/// <summary>The configuration dialog of one filter type; the fields describe the options of the filter.</summary>
/// <typeparam name="TOptions">The options type of the filter.</typeparam>
public abstract class TriggerFilterDialog<TOptions> : OptionsDialog<TOptions>, ITriggerFilterDialog
    where TOptions : class
{
    /// <summary>Gets the filter type the dialog configures.</summary>
    public abstract Type FilterType { get; }
}
