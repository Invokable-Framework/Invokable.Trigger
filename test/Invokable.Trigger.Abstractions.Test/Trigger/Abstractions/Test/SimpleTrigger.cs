using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test;

/// <summary>A trigger without options for the factory tests.</summary>
public sealed class SimpleTrigger : ITrigger
{
    /// <inheritdoc />
    public Task<bool> ShouldTriggerAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(true);
    }
}
