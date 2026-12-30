# Architecture

## One vertical per part of the domain

The system is split into **verticals**, one per bounded context. Each is its own project and owns its part from top to bottom.

- **`Contracts/`** is what the rest of the code may use.
- **`Wiring/`** is how it's plugged in.
- **Everything else is `internal`.**

Verticals talk in two ways, and only two:

1. **Contracts.** One sends another's command or query, or listens to its events.
2. **Published ports.** A read interface in `Domain`, for frequent reads, and when a direct reference would close a circle. Shared logic is a domain service both can see.

**Never join another vertical's tables.**

## Dependencies point inward

```
SharedKernel <- Domain <- Application <- Data <- verticals <- Web <- CompositionRoot
```

- **SharedKernel** is the game itself.
- **Domain** holds entities, domain services, and the ports.
- **Application** runs use cases.
- **Data**, and each vertical's own `Infrastructure/`, fills the ports.
- **Web** shows pages. No business rules.
- **CompositionRoot** connects it all.

## Ports and adapters

Everything outside the process is reached through an interface the domain owns, with one implementation behind it.

## Domain-driven, where it pays

- **A value type can't hold a bad value.** It's made by `From(...)`, which throws.
- **Rich models where there are rules to keep, plain records where there aren't.** Who may do what lives in the model, not in the handler.
- **A "saga" here is a class that groups one feature's handlers,** not a state machine.

## Work that happens later

- What follows from a command goes on the bus, and the vertical that owns it picks it up. **The bus is in memory: a message in flight dies with the process.** So a consumer can safely run twice, and anything that must happen is also scheduled.
- **When one step needs another's result, one consumer runs them in order** and then publishes the finished fact.
- **A read model is filled once, slowly, and events keep it up to date.** The fill takes a few players or charts at a time and saves them before it goes on. No job works everybody out in one go. What a lost message missed is found by asking who's behind, not by starting over.
- Recurring work is a job that publishes one message.

## Held by tests

The tests are in `ScoreTracker.Tests/ArchitectureTests/`, and each explains its own rule.
