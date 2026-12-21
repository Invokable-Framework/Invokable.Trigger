using Invokable.Trigger.Configuration;
using Invokable.WebService.UI.Builder;
using System;
using System.Collections.Generic;

namespace Invokable.Trigger.Dialogs;

/// <summary>The configuration dialog of the file trigger: the watched directory and the file name pattern.</summary>
public sealed class FileTriggerDialog : TriggerDialog<FileOptions>
{
    /// <inheritdoc />
    public override Type TriggerType => typeof(FileTrigger);

    /// <inheritdoc />
    public override string Title => "File watcher";

    /// <inheritdoc />
    public override string Describe(FileOptions options) => $"Files — {options.Directory} ({options.Pattern})";

    /// <inheritdoc />
    public override object CreateDefault() => new FileOptions(string.Empty, "*.*");

    /// <inheritdoc />
    protected override void Build(DialogBuilder<FileOptions> dialog)
    {
        dialog.Text(o => o.Directory, "Directory")
            .Required()
            .Help("The directory the trigger watches; it may be created later.");

        dialog.Text(o => o.Pattern, "Pattern")
            .Default("*.*")
            .Help("The file name pattern, for example *.xml.");
    }

    /// <inheritdoc />
    protected override void Validate(FileOptions options, IDictionary<string, string> errors)
    {
        if (string.IsNullOrWhiteSpace(options.Directory))
        {
            errors["directory"] = "The directory must not be empty.";
        }
    }
}
