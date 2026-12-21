namespace Invokable.Trigger;

/// <summary>The options of the interval trigger.</summary>
/// <param name="Interval">The minimum time between two firings.</param>
public sealed record IntervalOptions(TimeSpan Interval);
