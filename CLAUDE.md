# PumpItUpScoreTracker

PIU Scores: a Blazor Server site and MVC API for tracking Pump It Up scores, leaderboards, tournaments and progress.

**Prefer the simple fix.** When reasonable, remove or change what caused a problem before adding a branch, an option or a guard around it. That goes for these docs too: correct the line that misled, and don't add a rule for one mistake.

@docs/ARCHITECTURE.md

## Docs

- **What each feature does:** `docs/specs/`, kept the way [docs/SPECS.md](docs/SPECS.md) says. To find one, run `git grep "^# " docs/specs`, or search for the page, endpoint or job it claims.
- **The standing rules:** `docs/ARCHITECTURE.md`, "Architecture conventions" below, and [docs/UX-GUIDELINES.md](docs/UX-GUIDELINES.md) for anything on screen. They change only when the owner has approved the words.
- **One effort's technical decisions:** `docs/adr/`. An ADR is never cited as a standing rule. It moves to `docs/adr/archive/` when its effort is done.
- **How to** [run it](docs/HOW-TO-RUN.md), [test it](docs/HOW-TO-TEST.md), [build a component](docs/HOW-TO-BUILD-COMPONENTS.md), [name things](docs/DOMAIN.md), [translate it](docs/LOCALIZATION.md).
- **When they change:** a spec is written before the work that builds it, and each pull request carries its own part. Some drift during a run is fine, and the final review corrects it. The other docs are brought up to date once, when the work goes live.
- **What no doc holds:** a list of every project, table, job, page or spec (the code is the list), or history (git has it). Don't add another kind of doc without asking.

### Ticket skills

`.claude/skills/epic-run/` is the owner's workflow, from idea to live. An outside contributor's session doesn't run it. Its tickets, mocks, logs and review findings live outside the repo, in the owner's notes: the repo is public, and a finding may be a security hole.

## Commands

From the repo root. The solution is `ScoreTracker/ScoreTracker.sln`.

- **Run:** `dotnet run --project ScoreTracker/ScoreTracker.AppHost`. It needs Docker, starts SQL Server, applies migrations and lets you sign in without a password.
- **Build:** `dotnet build ScoreTracker/ScoreTracker.sln -c Debug`. Never Release while the app may be running: it leaves the app on mismatched files, and the errors look like real bugs.
- **Fast tests, no Docker:** `dotnet test` on `ScoreTracker/ScoreTracker.Tests`, `ScoreTracker/ScoreTracker.Tests.Api` and `ScoreTracker/ScoreTracker.Tests.Components`.
- **Slow tests, Docker:** `dotnet test` on `ScoreTracker/ScoreTracker.Tests.Integration` and `ScoreTracker/ScoreTracker.Tests.E2E`.
- **Exploration:** `ScoreTracker.ExplorationTests` is a workbench, not a test suite. It talks to real systems, read-only unless the owner says otherwise, and CI never runs it. Ask before running a probe that costs money, posts or signs in, and say what it costs.
- **CI** (`azure-pipelines.yml`) builds `main`, never a pull request: whoever opens one has run its tests ([HOW-TO-TEST.md](docs/HOW-TO-TEST.md#running-the-tests) says which). A merge that changes code or tests cancels the older runs still building, runs all five suites, waits for the owner's approval, then applies migrations and deploys. The approval comes once the build and the fast suites have passed: a slow suite that fails shows, and doesn't stop a release. CodeQL still reads every pull request.

## Architecture conventions

The working rules behind `docs/ARCHITECTURE.md`. A test named here explains its own rule. This section changes only when the owner has approved the words.

### Layers and packages

`SharedKernel <- Domain <- Application <- Data <- verticals <- Web <- CompositionRoot`

- **A new package, or a project reference against this order, is a question for the owner.** Tests hold the order for SharedKernel, Domain and Application (`LayerDependencyTests`) and the packages for the rest (`ProjectReferenceTests`).
- **Only `Contracts/` and `Wiring/` are public** in a vertical (`VerticalBoundaryTests`). MassTransit's scan skips internal types, so a vertical registers its own consumers through a hook listed in `VerticalConsumers.AddAll`.
- **A vertical that talks to a remote system owns its client.** A client from the factory gives up after 30 seconds, so a long download makes its own `HttpClient`.
- **Nothing that ships can spend money on a language model without `ClaudeApi:ApiKey`.** The one-at-a-time port, `ILanguageModelClient`, has no implementation on purpose: a handler that needs it stops the app from starting.
- **Unfinished work ships behind a toggle.** One per epic, listed in `FeatureToggle` (Domain) and set on `/Admin/Toggles`: Dark, Semi-Dark (the owner only) or Live. A gate asks `FeatureGate.IsOn`, or `IFeatureToggleReader.IsOnFor` outside a page, and never compares states. What reaches people without a page waits for Live.

### Messages

- **Queries are `*Query : IQuery<T>`, commands `*Command`, events past-tense `*Event`.** Folder, name and interface must agree (`MessageTaxonomyTests`).
- **Pages, components and controllers go through `IMediator` only:** no repository, DbContext or HttpClient.
- **A bus message is rebuilt from JSON.** A value type that keeps its value in a private field needs a `[JsonConverter]` on the type itself, or it arrives empty with no error (`BusMessageSerializationTests`).
- **A recurring job** is one method on `RecurringJobRunner` that publishes one message, plus its `AddOrUpdate` line in `Program.cs`. Times are UTC, Hangfire is the only scheduler, and `PreventRecurringJobs` parks every job. The spec that covers the work claims the job.

### Ports

- `I*Repository`, `I*Client`, `I*Accessor`. Shared ones live in `Domain.SecondaryPorts`, a vertical's own inside it. One implementation each; the EF one is `EF<Port>`.
- **A port implemented in `Data` registers itself,** as transient. Anything else is registered by hand. One that needs ASP.NET lives in `Web/Accessors/`.

### Cache keys

- A cache key that names a mix comes from `CacheKeys`: `Mix` when everyone gets the same answer, `Viewer` when it depends on who's looking (`CacheKeyTests`). The wrong one shows a player someone else's numbers, with no error.

### The public API

- `api/*` (v1) is frozen. A v2 parameter that takes several values reads them through `Picks`, never `Enum.TryParse`, which quietly merges two values into a wrong one.

### Domain models

- `sealed record` by default. A value type is made by `From(...)`, which throws a domain exception.
- **What a mix is comes from its profile,** `MixProfiles.For(mix)`: scoring, grades, plates, official site, platform. Never branch on `mix == ...` to answer one of those; add a field. Ask `UsesPhoenix2Pumbility()` for Phoenix 2's PUMBILITY rules, `HasPumbility()` before pricing (`PumbilityScoring` throws without it), and `TypeOn(mix)` for what a mix calls its doubles.
- **A new mix needs four things:** an enum value, a profile, a Guid in `MixIds` and a row in `scores.Mix`.
- MediatR is allowed in `Domain` on purpose.

### The database

- **One DbContext,** `ChartAttemptDbContext`. A vertical's tables live in the vertical and join it through `IDbModelContribution`, listed in `VerticalModelContributions.All()`. Leave one out and the next migration drops its tables.
- Repositories take `IDbContextFactory` and make a context per call.
- **Season rows hide behind the `AllTime` filter.** Raw SQL on those tables says `SeasonId = 0` itself (`SeasonRawSqlTests`).
- **New migration:** from `ScoreTracker.Data`, `dotnet ef migrations add <Name> --startup-project ../ScoreTracker.CompositionRoot`. Never edit one that has run. Production applies them in the deploy; the app never does.
- **Tables are never dropped.** Replace the generated `DropTable` with `ALTER SCHEMA archive TRANSFER scores.<Table>`. No other old schema is a place for them.
- **An enum saved by name** must fit its column: a longer name needs a wider one.
- **A table that names a user** is deleted with the account, or says why not (`AccountPurgeCoverageTests`). With two user columns, `[PurgeKey]` says which one owns the row.

### Comments

- **The code carries none** (`CodeCarriesNoCommentsTests`). Two kinds stay: `///` on the public API, which Swagger prints, and the architecture tests' own texts. A rule goes in a spec, a trap goes in a test.

### Old traps

Each is a mistake that gives no error, and no test or spec holds it.

- **Every call names its mix.** Many still default to Phoenix 1, so a forgotten one answers for the wrong game.
- **A score's source is only a label.** Typed, uploaded, tool and imported scores take the same path.
- **A field that means the wrong thing is redefined,** never given a twin beside it.
- **Imported history is never deleted.** Filter it when reading.
- **Every SQL statement costs about 30 ms in production,** because the app and the database are in different regions. Count statements before reading query plans.
- **Two indexes on the same columns both need a name,** or the next migration drops the first.
- **SQL run through `ExecuteSqlRaw` can't hold a literal `{`.** Pass JSON as a parameter.
- **Writing to the cache always passes an expiry.** Without one the entry never leaves.
- **Never read the play history off `ScoreImportCompletedEvent`:** it fires before the plays are saved.
- **`cond ? null : name` throws.** Cast to `(Name?)`.
- **Live pages don't prerender.** A page search engines need is a static one, and going to one from code passes `forceLoad: true`.
- **A panel that saves tells its page to reload,** and a test renders the two together.

### Known gaps

Accepted, so don't report them, and don't add to them:

- `Data` references `Application`, and so do Randomizer and OfficialMirror. Each ends by moving a query into its vertical, not by deleting it.
- Twelve files in `Web` still inject a repository.

## UI conventions

[docs/UX-GUIDELINES.md](docs/UX-GUIDELINES.md) has the rules and the reasons. These break the build, or are easy to miss:

- **No color literals** in `Pages/`, `Components/` or `Shared/`: use the theme's tokens or `ThemeScales` (`UiColorTokenTests`).
- **One concept, one component:** `DifficultyBubble`, `LetterGradeIcon`, `ScoreBreakdown`, `PeerScore`, `UserLabel`. A new concept gets a new shared one.
- **Three densities,** Comfortable, Compact and Table, remembered per page as `Density__<Page>`. Never a fourth.
- **Every text goes through `L[...]`.** What goes live lands in all nine languages, in alphabetical place (`LocalizationKeyTests`).
- **Stylesheets and scripts** load through `@Assets["..."]`. A Razor Page uses `asp-append-version` instead (`StaticAssetVersioningTests`).
- **PUMBILITY is rounded only on screen** (`PumbilityPrecisionTests`).
- **A live text box uses `@bind`,** never `value` beside `@oninput`, which loses keystrokes on the real site and never on localhost (`LiveValueWriteBackTests`).
- **No raw error text outside `Pages/Admin/`** (`DiagnosticExposureTests`).
- **A masked field tells password managers what it is,** through `PasswordManagerHints` (`PasswordFieldAutofillTests`).
- **A piugame session is never saved** (`SessionModeNeverPersistsBodyTests`). `RedactedString` doesn't protect one: it hides the value on screen and saves the real one.

## Tests

Read [docs/HOW-TO-TEST.md](docs/HOW-TO-TEST.md) before writing one. In short: each thing once, at the lowest level that would catch the break; xUnit and Moq and nothing else; SQL Server is never faked; a test that proves a requirement carries `[Trait("Verifies", "<ID>")]`; and a new architecture test starts with nothing breaking it.
