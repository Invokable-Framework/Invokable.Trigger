namespace Invokable.Trigger;

/// <summary>The options of the after trigger.</summary>
/// <param name="Delay">The time between the registration of the job and its single firing.</param>
public sealed record AfterOptions(TimeSpan Delay);
