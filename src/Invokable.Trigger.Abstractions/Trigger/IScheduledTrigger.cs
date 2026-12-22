using System;

namespace Invokable.Trigger;

/// <summary>A trigger that announces the next point in time it wants to run; the engine sleeps until then instead of polling at the tick interval.</summary>
/// <remarks>Times are UTC — triggers calculate in UTC, a UI may present them locally. The trigger advances the occurrence itself after firing; when the occurrence is due, the engine evaluates <see cref="ITrigger.ShouldTriggerAsync"/>.</remarks>
public interface IScheduledTrigger : ITrigger
{
    /// <summary>Gets the next UTC point in time the trigger wants to run, or <see langword="null"/> when it will not fire again.</summary>
    DateTime? NextOccurrence { get; }
}
