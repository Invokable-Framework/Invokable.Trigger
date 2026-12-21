using Invokable.Observability;
using System.Text.Json.Serialization;

namespace Invokable.Trigger;

/// <summary>The options of the job event trigger.</summary>
/// <param name="SourceJobId">The identifier of the job whose execution the trigger reacts to.</param>
/// <param name="Type">The lifecycle kind of the source execution the trigger reacts to.</param>
public sealed record JobEventOptions(string SourceJobId, JobExecutionEventType Type);
