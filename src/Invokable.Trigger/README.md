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
