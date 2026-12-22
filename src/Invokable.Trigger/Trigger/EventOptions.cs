namespace Invokable.Trigger;

/// <summary>The options of the event trigger.</summary>
/// <param name="EventType">The full name of the event type the trigger reacts to.</param>
/// <param name="SourceJobId">The optional identifier of the job the event must originate from; <see langword="null"/> reacts to every source.</param>
public sealed record EventOptions(string EventType, string? SourceJobId = null);
