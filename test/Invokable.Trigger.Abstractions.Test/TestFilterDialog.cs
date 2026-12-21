using Invokable.Filter;
using Invokable.Trigger.Dialogs;
using Invokable.WebService.UI.Builder;
using System;

namespace Invokable.Trigger.Abstractions.Test;

/// <summary>The dialog of the test filter.</summary>
public sealed class TestFilterDialog : TriggerFilterDialog<TestFilterOptions>
{
    /// <inheritdoc />
    public override Type FilterType => typeof(TestFilter);

    /// <inheritdoc />
    public override string Title => "Test filter";

    /// <inheritdoc />
    public override string Describe(TestFilterOptions options) => $"Test filter — {options.Name}";

    /// <inheritdoc />
    public override object CreateDefault() => new TestFilterOptions("none");

    /// <inheritdoc />
    protected override void Build(DialogBuilder<TestFilterOptions> dialog)
    {
        dialog.Text(o => o.Name, "Name").Required();
    }
}
