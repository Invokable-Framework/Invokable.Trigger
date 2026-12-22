# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0] — planned

### Added

- `Invokable.Trigger.Abstractions` — the trigger engine: the builder DSL on the job description and the trigger scope, the filter contracts, and the hosted engine service that evaluates the triggers.
- `Invokable.Trigger` — the standard set: interval, daily, weekly, at, after, on-failure, file-watcher, event, and job-event triggers plus the time-window, days, and max-executions filters — with their dashboard configuration dialogs and targeted options services.
