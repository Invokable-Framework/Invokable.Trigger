# Invokable.Trigger

The standard triggers and filters of [Invokable.Trigger.Abstractions](../Invokable.Trigger.Abstractions/README.md) — the trigger engine for [Invokable.Core](https://github.com/Invokable-Framework/Invokable.Core). Extension authors with their own triggers reference the abstractions package only; this package adds the ready-made set. All times are UTC — a UI may present them locally.

## Triggers

| Method | Behavior |
|---|---|
| `.Interval(TimeSpan)` | Fires on the first evaluation and then at most once per interval; the trigger keeps its own firing state, so a slow tick cannot fire it twice. |
| `.Daily("10:00")` | Fires once per day at the UTC time of day; a scheduled trigger — the engine sleeps until the occurrence. |
| `.Weekly(Weekdays.Workdays, "06:00")` | Fires on the enabled days of the week at the UTC time of day; a scheduled trigger, and a weekly trigger without an enabled day never fires. |
| `.At("2026-12-24T18:00:00Z")` | Fires exactly once at the UTC moment; a moment that already lies in the past when the trigger is created never fires. |
| `.After(TimeSpan.FromMinutes(30))` | Fires exactly once after the delay from the registration of the job. |
| `.OnFailure()` | Fires when the last execution of the job failed — the natural retry loop: the re-run becomes the new last execution, and the trigger fires again if it fails again. |
| `.FileWatcher("inbox", "*.xml")` | Fires when a matching file in the directory changed or appeared since the last firing; the detection is polled against the newest last-write time, the watermark starts at the registration (the existing files do not fire), and a missing directory stays silent. The trigger signals only — the job discovers the files itself. |
| `.OnEvent<OrderReceivedEvent>()` | Fires when an event of the type was published since the last firing — own domain events included, without any registration. |
| `.OnEvent("Type.Full.Name", "source-job")` | The string variant with an optional source-job filter. |
| `.OnJobEvent("source-job", JobExecutionEventType.Completed)` | Fires when the source job's execution reached the lifecycle kind — the successor chain of the job system. |

## Filters

| Method | Behavior |
|---|---|
| `.TimeWindowFilter("10:00", "12:00")` | Vetoes executions outside the UTC window; the window is start-inclusive and end-exclusive, and a window whose start is after its end crosses midnight ("22:00" – "06:00"). |
| `.DaysFilter(Weekdays.Workdays)` | Vetoes executions outside the enabled days of the week (UTC); an allow-list, consistent with the time window. |
| `.MaxExecutions(100, TimeSpan.FromHours(24))` | Vetoes executions once the job reached the limit within the sliding window; the counting is based on the recorded job tasks, so the in-memory task cache bounds the visible history. |

The filters chain on the trigger they belong to — for example the bounded retry loop: the job runs once through `.After(TimeSpan.FromSeconds(20))`, and a second trigger scope re-runs it after every failure, bounded by the max-executions filter:

```csharp
.Id("retry-demo")
.Trigger(trigger => trigger.After(TimeSpan.FromSeconds(20)))
.Trigger(trigger => trigger.OnFailure()
    .MaxExecutions(3, TimeSpan.FromMinutes(10)))
```

## Getting started

The trigger modules opt in to the module auto-discovery — referencing the package and adding the job configuration is all an application does:

```csharp
services.AddInvokable(configure =>
{
    configure.ConfigureJobs(jobs =>
    {
        jobs.Add<ReportWorker>(worker => worker.GenerateAsync)
            .Id("report")
            .Trigger(trigger => trigger.Interval(TimeSpan.FromMinutes(5))
                .TimeWindowFilter("08:00", "18:00"))
            .Trigger(trigger => trigger.Daily("22:00"));
    });
});
```

The explicit `configure.AddTriggers()` call remains for clarity or to configure the engine options; a module type is applied at most once, so both paths can be mixed. The trigger and its filters chain on the same trigger-scoped builder; every `.Trigger(...)` call scopes another trigger. With [Invokable.Storages](../../Invokable.Storages/README.md) enabled the configuration survives application restarts, and every firing appears as a job task in the dashboard.

## Events as triggers

`AddTriggers()` registers an event bridge that feeds **every** Invokable event into the signal service — the built-in job execution events as well as own domain events. Publishing an event is all an application does:

```csharp
public sealed record OrderReceivedEvent(string OrderId) : IInvokableEvent;

await publisher.PublishAsync(new OrderReceivedEvent("42"));
```

```csharp
jobs.Add<ProcessOrderWorker>(worker => worker.ProcessAsync)
    .Id("process-order")
    .Trigger(trigger => trigger.OnEvent<OrderReceivedEvent>());
```

The job execution events drive the successor chains: `.OnJobEvent("nightly-report", JobExecutionEventType.Completed)` runs the follow-up whenever the source job completed.

## Configuration dialogs

The package ships the configuration dialogs of the standard set — one dialog per trigger and filter type, rendered by the [triggers dialog](../Invokable.Trigger.Abstractions/README.md) behind the gear button of a job. The dialogs and the targeted services load through the module auto-discovery; the explicit call remains optional:

```csharp
configure.AddStandardTriggerDialogs();   // optional — the module is auto-discovered
```

The **Triggers** tab lists the configured triggers of the job — one entry per trigger with its fields and the fields of its filters — and adds new triggers through the type picker. Removing an entry restructures the dialog; **Save** validates, persists the configuration, and applies it to the running application immediately.

## Targeted services

Every standard trigger and filter also provides a **service** — the programmatic counterpart to the dialogs, for the developer who reads, creates, updates, or removes a configuration in code:

```csharp
var triggers = serviceProvider.GetRequiredService<IntervalTriggerService>();

await triggers.CreateAsync("report", new IntervalOptions(TimeSpan.FromMinutes(5)));  // append a trigger
await triggers.UpdateAsync("report", new IntervalOptions(TimeSpan.FromMinutes(10))); // edit the first occurrence
var current = await triggers.ReadAsync("report");                                    // read the options
await triggers.RemoveAsync("report");                                                // remove it again

var windows = serviceProvider.GetRequiredService<TimeWindowFilterService>();
await windows.AddAsync("report", new TimeWindowOptions(new TimeOnly(8, 0), new TimeOnly(18, 0)));
```

The addressing is type-scoped: the index selects the n-th occurrence of *that* trigger type, so a service never touches the triggers of another type. The filter services attach to the trigger at its declaration position. Every change commits like a dialog save — the description, the store, and the runtime registrations. The services load through the module auto-discovery (`AddStandardTriggerServices()` remains as the explicit call); custom trigger types derive from `TriggerOptionsService<TTrigger, TOptions>` / `TriggerFilterOptionsService<TFilter, TOptions>` in the abstractions package and register their service through dependency injection.

## Writing your own trigger dialog

A trigger type provides its configuration form through a dialog class; the fields describe the options, and load and submit are mechanical:

```csharp
public sealed class HeartbeatTriggerDialog : TriggerDialog<HeartbeatOptions>
{
	public override Type TriggerType => typeof(HeartbeatTrigger);
	public override string Title => "Heartbeat";
	public override string Describe(HeartbeatOptions options) => $"Heartbeat — every {options.EverySeconds} s";
	public override object CreateDefault() => new HeartbeatOptions(30);

	protected override void Build(DialogBuilder<HeartbeatOptions> dialog)
	{
		dialog.Number(o => o.EverySeconds, "Every (seconds)").Required();
	}

	protected override void Validate(HeartbeatOptions options, IDictionary<string, string> errors)
	{
		if (options.EverySeconds < 1) errors["everySeconds"] = "The interval must be at least 1 second.";
	}
}
```

Register the dialog through dependency injection (`services.AddSingleton<ITriggerDialog, HeartbeatTriggerDialog>()`); the triggers dialog discovers it and renders it as the entry form. A trigger type without a dialog falls back to a JSON editor of its raw configuration. The details, including the base classes and the structured field keys, are described in the [abstractions package](../Invokable.Trigger.Abstractions/README.md).
