namespace Invokable.Trigger;

/// <summary>The options of the at trigger.</summary>
/// <param name="Occurrence">The UTC moment the trigger fires at, exactly once, as an ISO round-trip string; a moment in the past never fires.</param>
public sealed record AtOptions(string Occurrence);
