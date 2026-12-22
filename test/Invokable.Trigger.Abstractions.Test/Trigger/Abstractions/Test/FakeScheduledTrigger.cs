using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test;

/// <summary>A programmable scheduled trigger for the engine tests.</summary>
public sealed class FakeScheduledTrigger : IScheduledTrigger
{
    /// <summary>Gets or sets the next occurrence the engine sleeps until.</summary>
    public DateTime? NextOccurrence { get; set; }

    /// <summary>Gets or sets whether the trigger fires when asked.</summary>
    public bool Fires { get; set; } = true;

    /// <summary>Gets how often the engine asked the trigger.</summary>
    public int Calls { get; private set; }

    /// <inheritdoc />
    public Task<bool> ShouldTriggerAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(Fires);
    }
}
