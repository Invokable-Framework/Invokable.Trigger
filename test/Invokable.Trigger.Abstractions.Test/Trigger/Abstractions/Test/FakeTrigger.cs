using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test;

/// <summary>A programmable trigger for the engine tests; it counts its calls and can throw.</summary>
public sealed class FakeTrigger : ITrigger
{
    private readonly Func<TriggerContext, bool> decision;

    /// <summary>Creates the trigger with a decision function; the default fires always.</summary>
    /// <param name="decision">The decision function receiving the context.</param>
    public FakeTrigger(Func<TriggerContext, bool>? decision = null)
    {
        this.decision = decision ?? (_ => true);
    }

    /// <summary>Gets or sets an exception thrown on every call; the engine must survive it.</summary>
    public Exception? ThrowOnCall { get; set; }

    /// <summary>Gets how often the engine asked the trigger.</summary>
    public int Calls { get; private set; }

    /// <inheritdoc />
    public Task<bool> ShouldTriggerAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        Calls++;

        if (ThrowOnCall is not null)
        {
            throw ThrowOnCall;
        }

        return Task.FromResult(decision(context));
    }
}
