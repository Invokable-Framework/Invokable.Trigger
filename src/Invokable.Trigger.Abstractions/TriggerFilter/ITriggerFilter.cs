using Invokable.Trigger;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.TriggerFilter;

/// <summary>Can prevent the execution a trigger requested; a single veto stops the execution.</summary>
public interface ITriggerFilter
{
    /// <summary>Decides whether the execution requested by the trigger may proceed.</summary>
    /// <param name="context">The context of the evaluation; the job and its last execution.</param>
    /// <param name="cancellationToken">The token that cancels the evaluation.</param>
    /// <returns><see langword="true"/> when the execution may proceed; <see langword="false"/> vetoes it.</returns>
    Task<bool> ShouldExecuteAsync(TriggerContext context, CancellationToken cancellationToken = default);
}
