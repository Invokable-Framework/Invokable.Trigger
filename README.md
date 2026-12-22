# Invokable.Trigger

[![CI](https://github.com/Invokable-Framework/Invokable.Trigger/actions/workflows/ci.yml/badge.svg)](https://github.com/Invokable-Framework/Invokable.Trigger/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/Invokable.Trigger.svg)](https://www.nuget.org/packages/Invokable.Trigger/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

The trigger engine for [Invokable.Core](https://github.com/Invokable-Framework/Invokable.Core) — jobs that run on a schedule, on events, or on file changes, with filters that veto individual executions.

The engine ships as two packages:

| Package | Purpose |
|---|---|
| `Invokable.Trigger.Abstractions` | The trigger engine: the builder DSL (`Trigger(...)` on the job description, `Interval(...)`, `Daily(...)`, `Weekly(...)` and friends on the trigger scope), the filter contracts, and the hosted engine service that evaluates the triggers. |
| `Invokable.Trigger` | The standard set: interval, daily, weekly, at, after, on-failure, file-watcher, event, and job-event triggers plus the time-window, days, and max-executions filters — with their dashboard configuration dialogs and targeted options services. |

Both modules load through the module auto-discovery; an explicit `AddInvokableModule<T>()` call is only needed to configure the engine options. All times are UTC — a UI may present them locally.

## Installation

```bash
dotnet add package Invokable.Trigger
```

The packages target .NET 8.0, 9.0, 10.0, and 11.0.

See the detailed guides in the package folders: [Invokable.Trigger.Abstractions](src/Invokable.Trigger.Abstractions/README.md) and [Invokable.Trigger](src/Invokable.Trigger/README.md).
