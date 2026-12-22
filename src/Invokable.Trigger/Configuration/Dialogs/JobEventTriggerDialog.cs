using Invokable.Observability;
using Invokable.Trigger;
using Invokable.Configuration;
using Invokable.WebService.UI.Builder;
using System;
using System.Collections.Generic;

namespace Invokable.Configuration.Dialogs;

/// <summary>The configuration dialog of the job event trigger: the source job and the lifecycle kind; the successor chain.</summary>
public sealed class JobEventTriggerDialog : TriggerDialog<JobEventOptions>
{
    /// <inheritdoc />
    public override Type TriggerType => typeof(JobEventTrigger);

    /// <inheritdoc />
    public override string Title => "After job";

    /// <inheritdoc />
    public override string Describe(JobEventOptions options) => $"After job {options.SourceJobId} — {options.Type}";

    /// <inheritdoc />
    public override object CreateDefault() => new JobEventOptions(string.Empty, JobExecutionEventType.Completed);

    /// <inheritdoc />
    protected override void Build(DialogBuilder<JobEventOptions> dialog)
    {
        dialog.Text(o => o.SourceJobId, "Source job")
            .Required()
            .Help("The identifier of the job whose execution this trigger reacts to.");

        dialog.Select(o => o.Type, "Event", options => options
            .Value(JobExecutionEventType.Queued)
            .Value(JobExecutionEventType.Started)
            .Value(JobExecutionEventType.Completed)
            .Value(JobExecutionEventType.Failed)
            .Value(JobExecutionEventType.Cancelled)
            .Value(JobExecutionEventType.TimedOut)
            .Value(JobExecutionEventType.Skipped));
    }

    /// <inheritdoc />
    protected override void Validate(JobEventOptions options, IDictionary<string, string> errors)
    {
        if (string.IsNullOrWhiteSpace(options.SourceJobId))
        {
            errors["sourceJobId"] = "The source job must not be empty.";
        }
    }
}
