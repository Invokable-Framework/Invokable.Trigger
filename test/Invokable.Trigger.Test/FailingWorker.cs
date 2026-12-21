using System.Threading.Tasks;

namespace Invokable.Trigger.Test;

/// <summary>The worker that always fails; the retry-loop demo job runs it.</summary>
public sealed class FailingWorker
{
    public Task RunAsync()
    {
        throw new InvalidOperationException("The retry demo fails on purpose.");
    }
}
