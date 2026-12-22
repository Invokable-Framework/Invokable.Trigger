using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test;

/// <summary>A trigger with constructor-bound options for the factory and module tests.</summary>
public sealed class TestTrigger : ITrigger
{
    /// <summary>Creates the trigger.</summary>
    /// <param name="options">The deserialized options.</param>
    public TestTrigger(TestTriggerOptions options)
    {
        Options = options;
    }

    /// <summary>Gets the options the factory injected.</summary>
    public TestTriggerOptions Options { get; }

    /// <inheritdoc />
    public Task<bool> ShouldTriggerAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(true);
    }
}
