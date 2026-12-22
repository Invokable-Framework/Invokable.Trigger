# Invokable.Trigger.Abstractions

Triggers and filters for [Invokable.Core](https://github.com/Invokable-Framework/Invokable.Core) — a small, extensible job-execution library for .NET. This package provides everything required to execute triggers: the contracts, the trigger engine, the trigger and filter services, and the builder DSL that attaches the trigger configuration of a job. Extension authors with their own triggers reference this package only — it carries no ASP.NET dependency.

## The mental model

- **A trigger decides on its own** whether it fires — a boolean decision per evaluation (`ITrigger`), or a point in time the engine sleeps until (`IScheduledTrigger`). The engine does not deduplicate firings; a trigger that must not fire twice keeps that state itself.
- **A filter can prevent** the execution a trigger requested (`ITriggerFilter`); the filters of a trigger run in declaration order and a single veto stops the execution.
- **The configuration is a feature of the job** — `.Trigger(...)` on the job description builder attaches it, and with [Invokable.Storages](../../../Invokable.Storages/README.md) enabled it survives application restarts (the database wins over the code).
- **The engine runs inside the application** — a hosted service that evaluates the registered triggers and executes the jobs through `IJobService`; every firing appears as a job task in the dashboard and the REST API.
- **Every event is a potential trigger** — the event bridge feeds all published events into the signal service; an event trigger consumes them since its last firing.

## Getting started

```csharp
services.AddInvokable(configure =>
{
    // The trigger module opts in to the module auto-discovery — referencing the
    // package is enough. The engine options are configured through the module:
    configure.AddInvokableModule<TriggerModule>(module => module.Options.TickInterval = TimeSpan.FromMilliseconds(250));

    configure.ConfigureJobs(jobs =>
    {
        jobs.Add<MyWorker>(worker => worker.RunAsync)
            .Id("my-job")
            .Trigger(trigger => trigger.Interval(TimeSpan.FromMinutes(5))
                .TimeWindowFilter("08:00", "18:00"));
    });
});
```

The trigger and its filters chain on the same trigger-scoped builder; every `.Trigger(...)` call scopes another trigger. A job may carry several triggers — including the same trigger more than once; the trigger implements its own protection.

## Writing your own trigger

Implement `ITrigger` and hang a fluent method on the trigger-scoped builder:

```csharp
public sealed record HeartbeatOptions(int EverySeconds);

public sealed class HeartbeatTrigger : ITrigger
{
	private readonly int everySeconds;
	private DateTime? lastFired;

	public HeartbeatTrigger(HeartbeatOptions options) => everySeconds = options.EverySeconds;

	public Task<bool> ShouldTriggerAsync(TriggerContext context, CancellationToken cancellationToken = default)
	{
		var now = DateTime.UtcNow;
		if (lastFired.HasValue && now - lastFired.Value < TimeSpan.FromSeconds(everySeconds))
		{
			return Task.FromResult(false);
		}

		lastFired = now;
		return Task.FromResult(true);
	}
}

public static class HeartbeatBuilderExtensions
{
	public static IJobTriggerBuilder Heartbeat(this IJobTriggerBuilder builder, int everySeconds)
		=> builder.AddTrigger(typeof(HeartbeatTrigger), typeof(HeartbeatOptions),
			JsonSerializer.Serialize(new HeartbeatOptions(everySeconds), TriggerJsonOptions.SerializerOptions));
}
```

The engine creates one trigger instance per job and definition through constructor injection — the options are deserialized from the configuration and passed as a constructor argument, alongside any service the trigger declares. `IScheduledTrigger` additionally announces its next UTC occurrence, and the engine sleeps until then instead of polling. Triggers resolve their time through `TimeProvider`; the host may replace the system source.

## How it runs

- **Materialization** — the module reads the trigger feature of every job in its `ConfigureJob` callback, after the persisted state was restored, and registers the trigger instances with their filters. The registration is idempotent: a job that no longer declares triggers loses them.
- **Evaluation** — the engine evaluates every registration at most once per `TriggerOptions.TickInterval` (default one second); scheduled triggers shorten the wait to their next occurrence. A disabled job is skipped before its trigger is asked.
- **Failure tolerance** — a failing trigger or filter is logged and skipped; the loop never blocks the execution pipeline. A removed job cleans up its registrations.

## Events as triggers

The trigger module registers the **event bridge** — a single `IInvokableEventHandler<IInvokableEvent>` that signals every published event to the `TriggerSignalService`. The handler contract is contravariant, so the one bridge matches every event registration: the built-in job execution events as well as own domain events reach the triggers without any per-event registration. The event trigger (`EventOptions`) consumes the signals since its last firing, filtered by event type and optionally by the source job; the job event trigger (`JobEventOptions`) filters the job execution events by their lifecycle kind — the successor chain.

## Targeted services

Besides the dialogs, every trigger and filter type can provide a **service** — the programmatic configuration path for developers. The base classes `TriggerOptionsService<TTrigger, TOptions>` and `TriggerFilterOptionsService<TFilter, TOptions>` read, create, update, and remove the configuration of their type on jobs; the addressing is type-scoped (the index selects the n-th occurrence of that trigger type), and every change commits like a dialog save through the `TriggerRegistrationService`. The standard set ships its services in the [Invokable.Trigger](../Invokable.Trigger/README.md) package (`AddStandardTriggerServices()`).

## Configuration dialogs

The package provides the **triggers dialog** — the dashboard form that edits the trigger configuration of a job behind its gear button. It is registered together with the engine through the trigger module, renders one entry per configured trigger, and adds new triggers through a type picker.

Each trigger and filter type provides its entry form through a **dialog class** (`ITriggerDialog` / `ITriggerFilterDialog`, base `TriggerDialog<TOptions>` / `TriggerFilterDialog<TOptions>`): the fields describe the options, and load and submit are mechanical — the configuration deserializes into the options, the validation runs, and the options serialize back. The dialogs of the standard set live in the [Invokable.Trigger](../Invokable.Trigger/README.md) package and load through the module auto-discovery; a trigger author registers their own dialog through dependency injection, and a trigger type without a dialog falls back to a JSON editor of its raw configuration.

Saving the dialog persists the feature (with Invokable.Storages enabled) **and applies it to the running application immediately** — the same registration path the startup uses, shared through the `TriggerRegistrationService`. The form fields of one entry address their options through structured keys (`triggers[0].interval`), which the dashboard collects as a tree.

## Packages

| Package | Purpose |
|---|---|
| `Invokable.Trigger.Abstractions` | The contracts, the engine, the services, the event bridge, and the DSL — everything to execute triggers. |
| `Invokable.Trigger` | The standard set: the time-based, file-based, event-based, and failure-based triggers plus the filters, their dialogs, and their targeted services. |
