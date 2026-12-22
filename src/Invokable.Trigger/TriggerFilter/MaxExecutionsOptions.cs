namespace Invokable.TriggerFilter;

/// <summary>The options of the max-executions filter.</summary>
/// <param name="Limit">The maximum number of executions within the window; the execution that reaches the limit is the last one admitted.</param>
/// <param name="Window">The size of the sliding window.</param>
public sealed record MaxExecutionsOptions(int Limit, TimeSpan Window);
