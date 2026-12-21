using Invokable;

namespace Invokable.Trigger;

/// <summary>The context of one trigger evaluation; shared by the trigger and its filters.</summary>
/// <param name="Job">The job the trigger belongs to.</param>
/// <param name="LastExecution">The last recorded execution of the job, or <see langword="null"/> when the job never ran.</param>
public sealed record TriggerContext(IJob Job, IJobTask? LastExecution);
