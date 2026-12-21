using Invokable;
using Invokable.Service;
using Invokable.Trigger;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Filter;

/// <summary>Vetoes executions once the job has reached the configured number of executions within the sliding window; the counting is based on the recorded job tasks.</summary>
/// <remarks>The recorded tasks are kept in memory and bounded by the job task cache — a cache eviction can shrink the visible history and relax the limit; a store-based counting is a later refinement.</remarks>
public sealed class MaxExecutionsFilter : ITriggerFilter
{
    private readonly MaxExecutionsOptions options;
    private readonly IJobTaskService jobTaskService;
    private readonly TimeProvider timeProvider;

    /// <summary>Creates the max-executions filter.</summary>
    /// <param name="options">The options with the limit and the window.</param>
    /// <param name="jobTaskService">Reads the recorded executions the limit counts.</param>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    public MaxExecutionsFilter(MaxExecutionsOptions options, IJobTaskService jobTaskService, TimeProvider? timeProvider = null)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.jobTaskService = jobTaskService ?? throw new ArgumentNullException(nameof(jobTaskService));
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public async Task<bool> ShouldExecuteAsync(TriggerContext context, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var recordedTasks = await jobTaskService.ReadTasksAsync(context.Job);
        var count = recordedTasks.Count(task => task.SignalDate >= now - options.Window);

        return count < options.Limit;
    }
}
