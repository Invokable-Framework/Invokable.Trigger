using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger;

/// <summary>Decides whether a job should be executed now; the trigger owns the decision and its own protection against repeated firing.</summary>
/// <remarks>The engine does not deduplicate firings — a trigger that should fire at most once per interval keeps that state itself.</remarks>
public interface ITrigger
{
    /// <summary>Decides whether the trigger fires for the current evaluation.</summary>
    /// <param name="context">The context of the evaluation; the job and its last execution.</param>
    /// <param name="cancellationToken">The token that cancels the evaluation.</param>
    /// <returns><see langword="true"/> when the trigger fires; the engine then evaluates the filters and executes the job.</returns>
    Task<bool> ShouldTriggerAsync(TriggerContext context, CancellationToken cancellationToken = default);
}
