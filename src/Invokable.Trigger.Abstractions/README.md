# Invokable.Trigger.Abstractions

Triggers and filters for [Invokable.Core](https://github.com/Invokable-Framework/Invokable.Core) — a small, extensible job-execution library for .NET. This package provides everything required to execute triggers: the trigger contracts, the trigger engine, the trigger and filter services, and the builder DSL that attaches the trigger configuration of a job.

- **A trigger decides on its own** whether it fires — a boolean decision, or a point in time when it should run.
- **A filter can prevent** the execution a trigger requested; one trigger carries any number of filters.
- **The configuration is a feature of the job** — `.Triggers(...)` on the job description builder attaches it, and with [Invokable.Storages](../../Invokable.Storages/README.md) enabled it survives application restarts automatically.

## Status

In development — the project structure is set up; the contracts, the engine, and the standard triggers are implemented in the current round.

## Development

While the Invokable packages are not published to nuget.org, they are packed into the local feed of this repository (`nuget.config` resolves `./local-feed` first):

```bash
dotnet pack ../Invokable.Core/src/Invokable.Abstractions/Invokable.Abstractions.csproj -o local-feed
dotnet pack ../Invokable.Core/src/Invokable/Invokable.csproj -o local-feed
dotnet pack src/Invokable.Trigger.Abstractions/Invokable.Trigger.Abstractions.csproj -p:UseLocalInvokable=false -o local-feed
dotnet pack src/Invokable.Trigger/Invokable.Trigger.csproj -p:UseLocalInvokable=false -o local-feed
```

Inside the umbrella repository the `UseLocalInvokable` switch builds against the local `Invokable.Core` projects instead of the packages; standalone repository builds (and CI) do not see the switch and fall back to the `PackageReference` entries — they restore from the local feed or nuget.org. The CI, nightly, and release workflows of the repository build `Invokable.Trigger.slnx` in Release with both test projects.
