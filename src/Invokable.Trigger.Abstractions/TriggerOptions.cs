namespace Invokable.Trigger;

/// <summary>The options of the trigger engine.</summary>
public sealed class TriggerOptions
{
    /// <summary>Gets or sets the maximum interval between two evaluations of the registered triggers; the default is one second.</summary>
    /// <remarks>Scheduled triggers wake the engine earlier through their <see cref="IScheduledTrigger.NextOccurrence"/>; the interval is the maximum time between evaluations.</remarks>
    public TimeSpan TickInterval { get; set; } = TimeSpan.FromSeconds(1);
}
