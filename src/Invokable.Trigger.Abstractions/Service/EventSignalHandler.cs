using Invokable.Observability;
using Invokable.Trigger.Service;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger.Service;

/// <summary>Signals every event of its closed event type to the trigger signal service; the bridge that makes events usable as triggers.</summary>
/// <remarks>
/// Registered as an open generic — the container constructs one bridge per published event type, because the
/// handler lookup resolves the exact service type. This reaches the built-in job execution events as well as
/// own domain events, without any per-event registration.
/// </remarks>
/// <typeparam name="TEvent">The event type the bridge is constructed for.</typeparam>
public sealed class EventSignalHandler<TEvent> : IInvokableEventHandler<TEvent>
    where TEvent : IInvokableEvent
{
    private readonly TriggerSignalService signalService;

    /// <summary>Creates the event signal handler.</summary>
    /// <param name="signalService">The signal service the events are recorded in.</param>
    public EventSignalHandler(TriggerSignalService signalService)
    {
        this.signalService = signalService ?? throw new ArgumentNullException(nameof(signalService));
    }

    /// <inheritdoc />
    public Task HandleAsync(TEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        string? sourceJobId = null;
        string? detail = null;

        if (@event is JobExecutionEvent executionEvent)
        {
            sourceJobId = executionEvent.Job?.Id;
            detail = executionEvent.Type.ToString();
        }

        signalService.Signal(typeof(TEvent).FullName!, sourceJobId, detail);
        return Task.CompletedTask;
    }
}
