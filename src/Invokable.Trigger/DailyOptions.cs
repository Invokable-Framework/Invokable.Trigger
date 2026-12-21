namespace Invokable.Trigger;

/// <summary>The options of the daily trigger.</summary>
/// <param name="TimeOfDay">The UTC time of day the trigger fires at.</param>
public sealed record DailyOptions(TimeOnly TimeOfDay);
