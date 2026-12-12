# Little Hours

An offline-first desktop focus companion with animated characters, customizable rooms, and session rewards.

## Tech stack

- C# / .NET 10
- Avalonia UI (MVVM)
- SQLite (planned)
- xUnit (planned)

## Architecture

A lightweight Clean Architecture structure:

- `src/Domain` — core business models and rules.
- `src/Application` — use cases and interfaces.
- `src/Infrastructure` — local persistence and operating-system integrations.
- `src/Desktop` — Avalonia views, view models, and animations.
- `tests` — automated tests.

See [Architecture](docs/architecture.md).


