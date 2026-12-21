using Invokable.Observability;
using Invokable.Trigger.Service;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger;

/// <summary>Fires when the configured lifecycle kind of the source job's execution arrived since the last firing; the successor chain of the job system.</summary>
/// <remarks>The guard is the last checked moment: the completion of the source job fires the trigger exactly once.</remarks>
public sealed class JobEventTrigger : ITrigger
{
    private readonly JobEventOptions options;
    private readonly TriggerSignalService signalService;
    private readonly TimeProvider timeProvider;
    private DateTime lastChecked;

    /// <summary>Creates the job event trigger.</summary>
    /// <param name="options">The options with the source job and the lifecycle kind.</param>
    /// <param name="signalService">The signal service the job events are recorded in.</param>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    public JobEventTrigger(JobEventOptions options, TriggerSignalService signalService, TimeProvider? timeProvider = null)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.signalService = signalService ?? throw new ArgumentNullException(nameof(signalService));
        this.timeProvider = timeProvider ?? TimeProvider.System;
        lastChecked = this.timeProvider.GetUtcNow().UtcDateTime;
    }

    /// <inheritdoc />
    public Task<bool> ShouldTriggerAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var hasSignal = signalService.HasSignalSince(
            typeof(JobExecutionEvent).FullName!,
            lastChecked,
            options.SourceJobId,
            options.Type.ToString());
        lastChecked = now;

        return Task.FromResult(hasSignal);
    }
}
