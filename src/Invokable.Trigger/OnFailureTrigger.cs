using Invokable;
using Invokable.Trigger;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger;

/// <summary>Fires when the last execution of the job failed; the natural retry loop — the re-run becomes the new last execution and the trigger fires again if it fails again.</summary>
/// <remarks>The trigger guards itself through the job task identifier: it reacts at most once per failed execution, so a slow tick cannot fire it twice for the same failure.</remarks>
public sealed class OnFailureTrigger : ITrigger
{
    private readonly TimeProvider timeProvider;
    private Guid? reactedTo;

    /// <summary>Creates the on-failure trigger.</summary>
    /// <param name="options">The options of the trigger; the trigger takes no configuration, the parameter exists for the uniform factory path.</param>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    public OnFailureTrigger(OnFailureOptions? options = null, TimeProvider? timeProvider = null)
    {
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public Task<bool> ShouldTriggerAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        var lastExecution = context.LastExecution;
        if (lastExecution is null || lastExecution.Status.Status != JobTaskStatusEnum.Failed)
        {
            return Task.FromResult(false);
        }

        if (reactedTo == lastExecution.JobTaskId)
        {
            return Task.FromResult(false);
        }

        reactedTo = lastExecution.JobTaskId;
        return Task.FromResult(true);
    }
}
