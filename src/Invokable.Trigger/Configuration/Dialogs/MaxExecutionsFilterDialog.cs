using Invokable.Configuration;
using Invokable.WebService.UI.Builder;
using System;
using System.Collections.Generic;
using Invokable.TriggerFilter;

namespace Invokable.Configuration.Dialogs;

/// <summary>The configuration dialog of the max-executions filter: the limit and the sliding window.</summary>
public sealed class MaxExecutionsFilterDialog : TriggerFilterDialog<MaxExecutionsOptions>
{
    /// <inheritdoc />
    public override Type FilterType => typeof(MaxExecutionsFilter);

    /// <inheritdoc />
    public override string Title => "Max executions";

    /// <inheritdoc />
    public override string Describe(MaxExecutionsOptions options) => $"Max {options.Limit} executions per {options.Window}";

    /// <inheritdoc />
    public override object CreateDefault() => new MaxExecutionsOptions(100, TimeSpan.FromHours(24));

    /// <inheritdoc />
    protected override void Build(DialogBuilder<MaxExecutionsOptions> dialog)
    {
        dialog.Number(o => o.Limit, "Limit")
            .Required()
            .Help("The maximum number of executions within the window.");

        dialog.Duration(o => o.Window, "Window")
            .Required()
            .Help("The size of the sliding window, for example 1.00:00:00 for one day.");
    }

    /// <inheritdoc />
    protected override void Validate(MaxExecutionsOptions options, IDictionary<string, string> errors)
    {
        if (options.Limit < 1)
        {
            errors["limit"] = "The limit must be at least 1.";
        }

        if (options.Window <= TimeSpan.Zero)
        {
            errors["window"] = "The window must be positive, for example 1.00:00:00.";
        }
    }
}
