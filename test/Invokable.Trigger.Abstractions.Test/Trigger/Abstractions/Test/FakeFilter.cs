using System;
using System.Threading;
using System.Threading.Tasks;
using Invokable.TriggerFilter;

namespace Invokable.Trigger.Abstractions.Test;

/// <summary>A programmable filter for the engine tests; it counts its calls.</summary>
public sealed class FakeFilter : ITriggerFilter
{
    /// <summary>Creates the filter; the default passes.</summary>
    /// <param name="passes">Whether the filter passes the execution.</param>
    public FakeFilter(bool passes = true)
    {
        Passes = passes;
    }

    /// <summary>Gets or sets whether the filter passes the execution.</summary>
    public bool Passes { get; set; }

    /// <summary>Gets or sets an exception thrown on every call; the engine must survive it.</summary>
    public Exception? ThrowOnCall { get; set; }

    /// <summary>Gets how often the engine asked the filter.</summary>
    public int Calls { get; private set; }

    /// <inheritdoc />
    public Task<bool> ShouldExecuteAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        Calls++;

        if (ThrowOnCall is not null)
        {
            throw ThrowOnCall;
        }

        return Task.FromResult(Passes);
    }
}
