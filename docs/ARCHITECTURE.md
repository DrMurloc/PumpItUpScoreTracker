# Architecture

Why the code is shaped this way: rules and reasons only. The code is the list of what exists, so nothing here names every project, table, job or page. This page changes only when the owner has approved the words.

## One vertical per part of the domain

The system is split into **verticals**, one per bounded context. Each is its own project and owns its part from top to bottom: the rules, the handlers, the tables and the code that reads them.

- **`Contracts/`** is what the rest of the code may use: commands, queries, their records, and the events the vertical publishes.
- **`Wiring/`** is how it's plugged in: its services, its bus consumers and its tables.
- **Everything else is `internal`,** so the compiler keeps it in.

Verticals talk in two ways, and only two:

1. **Contracts.** One sends another's command or query, or listens to its events.
2. **Published ports.** A read interface in `Domain`, for reads that happen all the time, and for when a direct reference would close a circle. When what two verticals share is logic rather than data, it's a domain service both can see.

**Never join another vertical's tables.** They are private storage, not a way in. That's what lets a vertical change its own data without anyone else noticing.

## Dependencies point inward

```
SharedKernel <- Domain <- Application <- Data <- verticals <- Web <- CompositionRoot
```

- **SharedKernel** is the game itself: value types, enums, charts and songs, the scoring engine. It references nothing.
- **Domain** holds entities, domain services, and the ports everything outside must fill. No database, no web, no vendor code.
- **Application** runs use cases. It never knows there's a web server in front of it or a SQL Server behind it.
- **Data**, and each vertical's own `Infrastructure/`, fills the ports.
- **Web** shows pages and turns requests into commands and queries. No business rules, no repositories.
- **CompositionRoot** connects it all. It's the only place that knows every concrete type.

## Ports and adapters

Everything outside the process - database, HTTP, files, email, Discord - is reached through an interface the domain owns, with one implementation behind it. Changing a vendor changes an adapter, never a rule. The same seam makes handlers testable: their tests mock ports and nothing else.

## Domain-driven, where it pays

- **A value type can't hold a bad value.** It's immutable and made by `From(...)`, which throws.
- **Rich models where there are rules to keep, plain records where there aren't.** Who may do what lives in the model, not in the handler.
- **Three kinds of message.** A query asks and changes nothing. A command tells. An event says what happened, in the past tense. Queries never travel the bus.
- **A "saga" here is a class that groups one feature's handlers,** not a state machine.

## Work that happens later

- A page or an endpoint sends a command or query, and its handler answers.
- What follows from it goes on the bus, and the vertical that owns it picks it up. **The bus is in memory: a message in flight dies with the process.** So a consumer can safely run twice, and anything that must happen is also scheduled.
- **When one step needs another's result, one consumer runs them in order** and then publishes the finished fact. Two consumers never race for it.
- **A read model is filled once, slowly, and events keep it up to date.** The fill takes a few players or charts at a time and saves them before it goes on. After that, an event changes only what it touches. No job works everybody out in one go: it holds everything at once, locks for too long, and one failure loses it all. What a lost message missed is found by asking who's behind, not by starting over.
- Recurring work is a job that publishes one message. The work itself is in the vertical.

## Held by tests

Most of these rules fail the build when broken. The tests are in `ScoreTracker.Tests/ArchitectureTests/`, and each explains its own rule. Rules are added, never removed. The working conventions behind them are in [CLAUDE.md](../CLAUDE.md).
