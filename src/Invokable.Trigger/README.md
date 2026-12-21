# Invokable.Trigger

The standard triggers and filters of [Invokable.Trigger.Abstractions](../Invokable.Trigger.Abstractions/README.md) — the trigger engine for [Invokable.Core](https://github.com/Invokable-Framework/Invokable.Core). Extension authors with their own triggers reference the abstractions package only; this package adds the ready-made time-based set. All times are UTC — a UI may present them locally.

## Triggers

| Method | Behavior |
|---|---|
| `.Interval(TimeSpan)` | Fires on the first evaluation and then at most once per interval; the trigger keeps its own firing state, so a slow tick cannot fire it twice. |
| `.Daily("10:00")` | Fires once per day at the UTC time of day; a scheduled trigger — the engine sleeps until the occurrence, and a run missed while the application was down fires on the next evaluation. |

## Filters

| Method | Behavior |
|---|---|
| `.TimeWindowFilter("10:00", "12:00")` | Vetoes executions outside the UTC window; the window is start-inclusive and end-exclusive, and a window whose start is after its end crosses midnight ("22:00" – "06:00"). |

## Getting started

```csharp
services.AddInvokable(configure =>
{
    configure.AddTriggers();

    configure.ConfigureJobs(jobs =>
    {
        jobs.Add<ReportWorker>(worker => worker.GenerateAsync)
            .Id("report")
            .Triggers(triggers => triggers
                .Trigger(trigger => trigger.Interval(TimeSpan.FromMinutes(5))
                    .TimeWindowFilter("08:00", "18:00"))
                .Trigger(trigger => trigger.Daily("22:00")));
    });
});
```

The trigger and its filters chain on the same trigger-scoped builder; every `.Trigger(...)` call scopes another trigger. With [Invokable.Storages](../../Invokable.Storages/README.md) enabled the configuration survives application restarts, and every firing appears as a job task in the dashboard.

## Configuration dialogs

The package ships the configuration dialogs of the standard set — one dialog per trigger and filter type, rendered by the [triggers dialog](../Invokable.Trigger.Abstractions/README.md) behind the gear button of a job:

```csharp
configure.AddTriggers();
configure.AddStandardTriggerDialogs();   // the Interval / Daily / Time window forms
```

The **Triggers** tab lists the configured triggers of the job — one entry per trigger with its fields and the fields of its filters — and adds new triggers through the type picker. Removing an entry restructures the dialog; **Save** validates, persists the configuration, and applies it to the running application immediately.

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
