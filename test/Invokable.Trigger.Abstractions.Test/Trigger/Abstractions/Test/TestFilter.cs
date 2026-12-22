using Invokable.TriggerFilter;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test;

/// <summary>A filter with constructor-bound options for the factory and module tests.</summary>
public sealed class TestFilter : ITriggerFilter
{
    /// <summary>Creates the filter.</summary>
    /// <param name="options">The deserialized options.</param>
    public TestFilter(TestFilterOptions options)
    {
        Options = options;
    }

    /// <summary>Gets the options the factory injected.</summary>
    public TestFilterOptions Options { get; }

    /// <inheritdoc />
    public Task<bool> ShouldExecuteAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(true);
    }
}
