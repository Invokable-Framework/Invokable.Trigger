using System;

namespace Invokable.TriggerFilter;

/// <summary>The options of the time-window filter.</summary>
/// <param name="Start">The UTC start of the window, inclusive.</param>
/// <param name="End">The UTC end of the window, exclusive.</param>
public sealed record TimeWindowOptions(TimeOnly Start, TimeOnly End);
