using Invokable.Trigger.Service;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger;

/// <summary>Fires when a signal for the configured event type arrived since the last firing; the events reach the signal service through the event bridge.</summary>
/// <remarks>The guard is the last checked moment: every signal after it fires the trigger exactly once, so a fast event source cannot fire it twice per evaluation.</remarks>
public sealed class EventTrigger : ITrigger
{
    private readonly EventOptions options;
    private readonly TriggerSignalService signalService;
    private readonly TimeProvider timeProvider;
    private DateTime lastChecked;

    /// <summary>Creates the event trigger.</summary>
    /// <param name="options">The options with the event type and the optional source job filter.</param>
    /// <param name="signalService">The signal service the events are recorded in.</param>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    public EventTrigger(EventOptions options, TriggerSignalService signalService, TimeProvider? timeProvider = null)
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
        var hasSignal = signalService.HasSignalSince(options.EventType, lastChecked, options.SourceJobId);
        lastChecked = now;

        return Task.FromResult(hasSignal);
    }
}
