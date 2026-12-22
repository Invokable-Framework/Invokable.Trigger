using Invokable.WebService.UI;

namespace Invokable.Configuration.Dialogs;

/// <summary>Contributes the triggers dialog to the dashboard; registered by <c>AddTriggers</c> through dependency injection.</summary>
public sealed class TriggerDialogsProvider : IDialogProvider
{
    /// <inheritdoc />
    public void ConfigureDialogs(IDialogCollection dialogs)
    {
        dialogs.Add<TriggersDialog>();
    }
}
