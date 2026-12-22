using Invokable.Trigger;

namespace Invokable.Service;

/// <summary>One registered trigger of a job.</summary>
/// <param name="JobId">The stable identifier of the job.</param>
/// <param name="Key">The key of the registration within the job; the definition index by default.</param>
/// <param name="Trigger">The trigger instance; it owns its state and its own protection against repeated firing.</param>
public sealed record TriggerRegistration(string JobId, string Key, ITrigger Trigger);
