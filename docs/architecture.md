# Architecture

Little Hours is a local-first desktop application built with lightweight Clean Architecture and MVVM.

## Responsibilities

- **Domain:** focus-session lifecycle, rewards, characters, and room customization rules. No UI, database, or operating-system dependencies.
- **Application:** use cases for starting/pausing/completing sessions, granting rewards, and customizing rooms; contracts for storage and time providers.
- **Infrastructure:** SQLite persistence and macOS/desktop integration behind application interfaces.
- **Desktop:** Avalonia UI, MVVM view models, sprites, and animations; acts as the composition root.

## Dependency direction

`Desktop -> Application -> Domain`  
`Desktop -> Infrastructure -> Application / Domain`

The Domain layer must not reference any other project. UI animations react to session state but do not determine elapsed time or business rules.


