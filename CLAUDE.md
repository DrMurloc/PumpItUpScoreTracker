# PumpItUpScoreTracker

PIU Scores: a Blazor Server site and MVC API for tracking Pump It Up scores, leaderboards, tournaments and progress.

**Prefer the simple fix.** When reasonable, remove or change what caused a problem before adding a branch, an option or a guard around it. That goes for these docs too: correct the line that misled, and don't add a rule for one mistake.

@docs/ARCHITECTURE.md

## Docs

- **What each feature does:** `docs/specs/`, kept the way [docs/SPECS.md](docs/SPECS.md) says.
- **The standing rules:** `docs/ARCHITECTURE.md`, "Architecture conventions" below, and [docs/UX-GUIDELINES.md](docs/UX-GUIDELINES.md) for anything on screen.
- **How to** [run it](docs/HOW-TO-RUN.md), [test it](docs/HOW-TO-TEST.md), [build a component](docs/HOW-TO-BUILD-COMPONENTS.md), [name things](docs/DOMAIN.md), [translate it](docs/LOCALIZATION.md).
- **Every doc but a spec changes only when the owner has approved the words.**
- **What no doc holds:** a list of every project, table, job, page or spec, or history. Don't add another kind of doc without asking.

## Commands

From the repo root.

- **Run:** `dotnet run --project ScoreTracker/ScoreTracker.AppHost`. It needs Docker.
- **Build:** `dotnet build ScoreTracker/ScoreTracker.sln -c Debug`. Never Release while the app may be running.
- **Fast tests, no Docker:** `dotnet test` on `ScoreTracker/ScoreTracker.Tests`, `ScoreTracker/ScoreTracker.Tests.Api` and `ScoreTracker/ScoreTracker.Tests.Components`.
- **Slow tests, Docker:** `dotnet test` on `ScoreTracker/ScoreTracker.Tests.Integration` and `ScoreTracker/ScoreTracker.Tests.E2E`.
- **Exploration:** `ScoreTracker.ExplorationTests` talks to real systems, read-only unless the owner says otherwise.
- **CI** (`azure-pipelines.yml`) builds `main`, never a pull request.

## Architecture conventions

- **A new package, or a project reference against the order in `docs/ARCHITECTURE.md`, is a question for the owner.**
- `ILanguageModelClient` has no implementation on purpose.
- **A toggle,** when the owner chose one, is in `FeatureToggle` (Domain) and set on `/Admin/Toggles`. One per epic.
- **Pages, components and controllers go through `IMediator` only.**
- `api/*` (v1) is frozen. A v2 parameter that takes several values reads them through `Picks`, never `Enum.TryParse`.
- **What a mix is comes from its profile,** `MixProfiles.For(mix)`. Never branch on `mix == ...` to answer that; add a field.

### Cache keys

- A cache key that names a mix comes from `CacheKeys`: `Mix` when everyone gets the same answer, `Viewer` when it depends on who's looking (`CacheKeyTests`).

### The database

- **New migration:** from `ScoreTracker.Data`, `dotnet ef migrations add <Name> --startup-project ../ScoreTracker.CompositionRoot`. Production applies them in the deploy.
- **Tables are never dropped.** Replace the generated `DropTable` with `ALTER SCHEMA archive TRANSFER scores.<Table>`.
- **An enum saved by name** must fit its column.

### Comments

- **The code carries none** (`CodeCarriesNoCommentsTests`), except `///` on the public API.

### Old traps

- **Every call names its mix.** Many still default to Phoenix 1.
- **A score's source is only a label.** Typed, uploaded, tool and imported scores take the same path.
- **Imported history is never deleted.** Filter it when reading.
- **Every SQL statement costs about 30 ms in production.**
- **Writing to the cache always passes an expiry.**
- **Never read the play history off `ScoreImportCompletedEvent`:** it fires before the plays are saved.
- **Live pages don't prerender.** Going to a static one from code passes `forceLoad: true`.

### Known gaps

Accepted, so don't report them, and don't add to them: twelve files in `Web` still inject a repository.

## UI conventions

- [docs/UX-GUIDELINES.md](docs/UX-GUIDELINES.md) has the rules and the reasons.
- **Every text goes through `L[...]`.**
- **A piugame session is never saved** (`SessionModeNeverPersistsBodyTests`). `RedactedString` doesn't protect one.

## Tests

Read [docs/HOW-TO-TEST.md](docs/HOW-TO-TEST.md) before writing one.
