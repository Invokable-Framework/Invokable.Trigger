using Invokable;
using Invokable.Filter;
using Invokable.Service;
using Invokable.Trigger;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Trigger.Service;

/// <summary>Evaluates the registered triggers in a loop and executes the jobs whose triggers fire and whose filters do not veto.</summary>
/// <remarks>The engine never blocks the execution pipeline: a failing trigger or filter is logged and skipped, a removed job cleans up its registrations, and the evaluation decisions are the trigger's own — the engine does not deduplicate firings.</remarks>
public sealed class TriggerEngine : BackgroundService
{
    private static readonly TimeSpan MinimumDelay = TimeSpan.FromMilliseconds(50);

    private readonly ITriggerService triggerService;
    private readonly ITriggerFilterService filterService;
    private readonly IJobService jobService;
    private readonly IJobTaskService jobTaskService;
    private readonly TriggerOptions options;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<TriggerEngine> logger;

    /// <summary>Creates the trigger engine.</summary>
    /// <param name="triggerService">The registry of the trigger registrations.</param>
    /// <param name="filterService">The registry of the filter instances.</param>
    /// <param name="jobService">Executes the jobs whose triggers fire.</param>
    /// <param name="jobTaskService">Supplies the last execution of a job for the trigger context.</param>
    /// <param name="options">The options of the engine.</param>
    /// <param name="logger">An optional logger.</param>
    /// <param name="timeProvider">The time source, or <see langword="null"/> for the system time.</param>
    public TriggerEngine(ITriggerService triggerService, ITriggerFilterService filterService, IJobService jobService, IJobTaskService jobTaskService, TriggerOptions options, ILogger<TriggerEngine>? logger = null, TimeProvider? timeProvider = null)
    {
        this.triggerService = triggerService ?? throw new ArgumentNullException(nameof(triggerService));
        this.filterService = filterService ?? throw new ArgumentNullException(nameof(filterService));
        this.jobService = jobService ?? throw new ArgumentNullException(nameof(jobService));
        this.jobTaskService = jobTaskService ?? throw new ArgumentNullException(nameof(jobTaskService));
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.logger = logger ?? NullLogger<TriggerEngine>.Instance;
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan delay;
            try
            {
                delay = await TickAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }

            try
            {
                await Task.Delay(delay, timeProvider, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>Runs one evaluation pass over every registered trigger and returns the delay until the next pass.</summary>
    /// <param name="stoppingToken">The token that stops the engine.</param>
    /// <returns>The time to wait before the next evaluation pass.</returns>
    internal async Task<TimeSpan> TickAsync(CancellationToken stoppingToken)
    {
        foreach (var registration in triggerService.ReadAll())
        {
            await EvaluateAsync(registration, stoppingToken);
        }

        return ComputeDelay(timeProvider.GetUtcNow().UtcDateTime);
    }

    private async Task EvaluateAsync(TriggerRegistration registration, CancellationToken stoppingToken)
    {
        var job = jobService.Find(registration.JobId);
        if (job is null)
        {
            triggerService.Remove(registration.JobId);
            filterService.Remove(registration.JobId);
            logger.LogDebug("The job {JobId} is no longer registered; its trigger {Key} was removed.", registration.JobId, registration.Key);
            return;
        }

        if (!job.Enabled)
        {
            return;
        }

        var context = new TriggerContext(job, await ReadLastExecutionAsync(job, stoppingToken));

        bool shouldTrigger;
        try
        {
            shouldTrigger = await registration.Trigger.ShouldTriggerAsync(context, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "The trigger {TriggerType} of the job {JobId} failed and was skipped.", registration.Trigger.GetType().FullName, registration.JobId);
            return;
        }

        if (!shouldTrigger)
        {
            return;
        }

        foreach (var filter in filterService.Read(registration.JobId, registration.Key))
        {
            bool passes;
            try
            {
                passes = await filter.ShouldExecuteAsync(context, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "The filter {FilterType} of the job {JobId} failed; the execution is skipped.", filter.GetType().FullName, registration.JobId);
                return;
            }

            if (!passes)
            {
                logger.LogDebug("The filter {FilterType} vetoed the execution of the job {JobId}.", filter.GetType().FullName, registration.JobId);
                return;
            }
        }

        try
        {
            await jobService.ExecuteAsync(job, stoppingToken);
            logger.LogInformation("The trigger {TriggerType} fired the job {JobId}.", registration.Trigger.GetType().FullName, registration.JobId);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Executing the job {JobId} through the trigger {TriggerType} failed.", registration.JobId, registration.Trigger.GetType().FullName);
        }
    }

    private async Task<IJobTask?> ReadLastExecutionAsync(IJob job, CancellationToken stoppingToken)
    {
        var recordedTasks = await jobTaskService.ReadTasksAsync(job);
        return recordedTasks.OrderByDescending(task => task.SignalDate).FirstOrDefault();
    }

    private TimeSpan ComputeDelay(DateTime now)
    {
        var delay = options.TickInterval;
        foreach (var registration in triggerService.ReadAll())
        {
            if (registration.Trigger is IScheduledTrigger scheduled && scheduled.NextOccurrence is { } next)
            {
                var until = next - now;
                if (until < delay)
                {
                    delay = until;
                }
            }
        }

        return delay < MinimumDelay ? MinimumDelay : delay;
    }
}
