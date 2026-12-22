using System.Threading.Tasks;

namespace Invokable.Trigger.Abstractions.Test;

/// <summary>The test job registered in the hosts so trigger executions resolve.</summary>
public sealed class TestWorker
{
    public Task RunAsync()
    {
        return Task.CompletedTask;
    }
}
