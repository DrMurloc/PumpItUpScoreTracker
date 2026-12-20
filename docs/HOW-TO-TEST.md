# How to Test

## Testing philosophy

This repo follows the classic **test pyramid**: many fast, isolated tests at the bottom; progressively fewer as tests get bigger, slower, and more integrated. The governing rule:

> **Use the lowest-level test that would catch the regression.** Move up a layer only when the lower layer would mock away the thing that might break.

The rungs, bottom to top:

1. **Unit tests** (`ScoreTracker.Tests/DomainTests/`) — value types, domain services, pure logic. Real domain objects, no mocks where avoidable, no I/O, no clock/RNG calls (seams below). This is where dense branching logic gets exhaustive coverage.
2. **Component tests** (`ScoreTracker.Tests/ApplicationTests/`) — MediatR handlers and sagas. Mock the Domain *ports* (repositories, `IBus`, clock), construct the real handler, assert returned values and `Verify` side effects. Note the MassTransit in-memory transport **is the production transport** — a test through `IBus` is exercising the real thing.
3. **Architecture tests** (`ScoreTracker.Tests/ArchitectureTests/`) — ratchets that enforce the layer rules, vertical public surfaces, and message taxonomy. Rules are added, never removed.
4. **API wire-shape approval tests** (`ScoreTracker.Tests.Api/`) — pin the exact JSON contracts of the public `api/*` endpoints. A failure means a partner-facing contract changed: that's breaking-change review territory, not a test to casually re-approve.
5. **Real-database integration tests** (`ScoreTracker.Tests.Integration/`) — run against a real SQL Server provisioned by Testcontainers, with migrations applied and Respawn resetting state between tests. For what only a real engine can verify: migrations, provider-specific SQL, constraints, transactions.
6. **E2E tests** (`ScoreTracker.Tests.E2E/`) — Playwright driving a headless Chromium against the **real web app on Kestrel** (real DI graph, real MassTransit in-memory bus, real migrations, real SQL Server via Testcontainers), with WireMock answering as phoenix.piugame.com from snapshotted pages. Reserved for **critical user workflows** whose breakage a lower rung can't see: the PIUGAME login flow, the score-import saga end to end, the tier-list page rendering.

Two hard rules on dependency realism:

- **SQL Server is never faked.** No EF in-memory provider, no SQLite substitute — those can't validate migrations, real SQL, indexes, or concurrency, and tests using them must not be called integration tests. Repository-level logic in the fast suite mocks the port instead.
- **Don't test through the browser what a lower rung covers.** The E2E suite exists for whole-workflow wiring (page → controller/circuit → handlers → bus → SQL → render), not for logic edge cases — a new scoring rule gets a unit test, not a browser test.

Tests are classified by **folder-as-tag**: the project/folder a test lives in *is* its classification — no per-test trait attributes to maintain, except `[Trait("Verifies", "<ID>")]`, which names the spec requirement a test proves ([SPECS.md](SPECS.md#tests-name-what-they-verify)).

## Running the tests

### Fast suites — no Docker required

```sh
# Unit + component + architecture tests
dotnet test ScoreTracker/ScoreTracker.Tests/ScoreTracker.Tests.csproj

# API wire-shape approval tests
dotnet test ScoreTracker/ScoreTracker.Tests.Api/ScoreTracker.Tests.Api.csproj

# Blazor component tests (bUnit, mocked data)
dotnet test ScoreTracker/ScoreTracker.Tests.Components/ScoreTracker.Tests.Components.csproj
```

These are the PR gate. Run all three before opening a PR. The granularity ladder for UI
work: component behavior belongs in the bUnit suite with mocked data; Playwright (below)
is reserved for critical whole-workflow user journeys.

### Integration suite — Docker required

```sh
dotnet test ScoreTracker/ScoreTracker.Tests.Integration/ScoreTracker.Tests.Integration.csproj
```

**Docker Desktop must be running.** The suite provisions its own ephemeral SQL Server 2025 container via Testcontainers (first run pulls the image, ~2 min), applies every EF migration, runs the tests with Respawn wiping the `scores` schema between them, and tears the container down. No local SQL setup or connection string needed.

### E2E suite — Docker required, browser auto-installed

```sh
dotnet test ScoreTracker/ScoreTracker.Tests.E2E/ScoreTracker.Tests.E2E.csproj
```

Boots the whole stack once per run: an ephemeral SQL Server (Testcontainers), a WireMock server impersonating phoenix.piugame.com (snapshotted pages in `ScoreTracker.Tests.E2E/PiuGame/Fixtures/`), the real web app hosted on Kestrel through `WebApplicationFactory.UseKestrel` (on any free port, so two runs can go at once), and a headless Chromium (downloaded automatically on first run, ~150 MB). No real PIU account and no network access to piugame needed — logins and imports run entirely against the stub. Like the integration suite, it is opt-in locally: run it before a PR that touches login, import, or page-level flows.

## The exploration workbench — manual only, never CI

`ScoreTracker.ExplorationTests` is a **manual-only workbench**, not a test suite: a sanctioned place to crawl live pages (**read-only unless the owner explicitly asks for a mutation**), download files, and try formulas against real data/images (OCR experiments will land here). It is named in no `dotnet test` step in `azure-pipelines.yml`, so it **never runs in CI**; it builds with the solution and is excluded from Sonar. Every test is config-gated and **skips** when its secrets are absent, so the assembly is inert by default. Nothing here is a feature guarantee — a formula that must hold belongs in `ScoreTracker.Tests` or `Tests.Integration`.

**A second key for the probes that spend money, post or sign in to a live site.** `[TranslationProbeFact]`, the Discord facts (`[DiscordCanaryFact]`, `[SessionShowcaseFact]`, `[DiscordRoleCanaryFact]`) and `[LiveSiteFact]` also skip unless the `PIU_EXPLORE` environment variable — a comma-separated list — names their area: `translations`, `discord`, `livesite`. Secrets configured for one probe therefore never start another, and a bare `dotnet test` of the project runs none of them. `[CatalogProbeFact]` is read-only against a local database and needs only its secret. The skip reason says which area to name.

```sh
PIU_EXPLORE=livesite dotnet test ScoreTracker/ScoreTracker.ExplorationTests/ScoreTracker.ExplorationTests.csproj --filter "FullyQualifiedName~PiuGameLiveSiteTests"
```

(PowerShell: `$env:PIU_EXPLORE = "livesite"` first.) **An agent asks the owner before running a probe that costs money or posts, and says what it costs** — the translation smoke run is a couple of cents and the sweep about $1.50; the Discord facts post to, or write a role in, the owner's lab server.

### Live-site probes — PIU account required

`ExplorationTests/LiveSite/` exercises every scraper method the score-import flow depends on **against the real phoenix.piugame.com** — the code most likely to break in production, since PIU changes their site without notice. GET-only crawls (read-only). They need a real PIU account and **skip automatically when none is configured**.

To run them locally, configure credentials once in the shared user-secrets store (the same one the Aspire AppHost uses):

```sh
dotnet user-secrets set "PiuTest:Username" "..." --project ScoreTracker/ScoreTracker.AppHost
dotnet user-secrets set "PiuTest:Password" "..." --project ScoreTracker/ScoreTracker.AppHost
```

(`PIU_TEST_USERNAME` / `PIU_TEST_PASSWORD` environment variables also work and take precedence.) Then, with `PIU_EXPLORE` naming `livesite`:

```sh
dotnet test ScoreTracker/ScoreTracker.ExplorationTests/ScoreTracker.ExplorationTests.csproj --filter "FullyQualifiedName~PiuGameLiveSiteTests"
```

### Catalog probes — a populated database required

`ExplorationTests/Catalog/` checks the parts of the domain that are hardcoded against catalog data. `TitleChartResolutionProbeTests` walks every chart-specific title in both title lists and asserts at least one real chart satisfies its `AppliesToChart` — the guard against a title naming a song the way the official requirement page abbreviates it ("Phalanx" for `Phalanx "RS2018 edit"`), which matches nothing and leaves the title frozen at zero forever with no error. CI cannot run this: its database is a migrated, empty schema, so every title would "fail" for the wrong reason. **Run it after editing a title's song/type/level, and after a mix's chart levels shift.** Read-only (SELECTs only).

Configuration (skips automatically when absent) — point it at the prod-synced local Aspire database or a read replica:

```sh
dotnet user-secrets set "CatalogProbe:ConnectionString" "Server=127.0.0.1,14330;Database=ScoreTracker;User Id=sa;Password=...;TrustServerCertificate=true" --project ScoreTracker/ScoreTracker.AppHost
```

(`SCORETRACKER_CATALOG_CONNECTION` also works and takes precedence.) Then:

```sh
dotnet test ScoreTracker/ScoreTracker.ExplorationTests/ScoreTracker.ExplorationTests.csproj --filter "FullyQualifiedName~TitleChartResolutionProbe"
```

The offline half of that guard — spelling drift between the two title lists, plus the corrected names pinned against regression — is `ScoreTracker.Tests/DomainTests/TitleSongNameTests`, and does run on every PR.

### Translation workbench — spends real money, manual runs only

`ExplorationTests/Pumbility/` is the PUMBILITY projection's measurement harness — the Phoenix 2 launch backtest behind (PERSTL-011, PMBPLAY-007): every Phoenix 2 player, every chart they hold a score on, the estimator run without them, truth = their actual score, reported as bias / MAE / how often an SS call was right — plus a reproduction of one account's "What to play next" list with the peers behind each row. It needs a populated database (`CatalogProbe:ConnectionString`, the prod-synced local Aspire instance) and skips without one. Read-only. One test in it is a **pin**: it runs `PeerEstimator` and the harness's own arithmetic on a fixed input and asserts they agree, so a change to either shows up here rather than as a silent drift between what was measured and what ships. Run it after touching the estimator, the peer definition, or the pricing.

```bash
dotnet test ScoreTracker/ScoreTracker.ExplorationTests/ScoreTracker.ExplorationTests.csproj --filter "FullyQualifiedName~PumbilityProjection"
```

`ExplorationTests/Translations/` renders 23 real community comments — English, Korean, Spanish and Portuguese — into es-ES, fr-FR, ko-KR and pt-BR across three model tiers, to find the cheapest one that still does the job. It is the only place in the solution that calls a metered LLM: the `ILanguageModelClient` Domain port has no implementation in `Data` and no DI registration, so nothing that ships can reach one.

**Every run bills the owner's account.** Run `SmokeOneCommentOnSonnet` first (a couple of cents, proves the plumbing) before `SweepThreeArmsOverTheCorpus` (~$1.50, writes a markdown report). `BatchTransportTests` proves the Batch API path separately — batching halves the bill and suits production, but an hour-long round trip is an hour per prompt revision, so the sweep runs synchronously.

Configuration (skips automatically when absent): `PIU_EXPLORE` naming `translations`, and `ClaudeApi:ApiKey` in the shared AppHost user-secrets store — only that configured key arms it, never an `ANTHROPIC_API_KEY` already in the environment. The report lands in `%TEMP%/scoretracker-translation-probe/sweep.md` unless `SCORETRACKER_TRANSLATION_REPORTS` says otherwise.

```sh
dotnet test ScoreTracker/ScoreTracker.ExplorationTests/ScoreTracker.ExplorationTests.csproj --filter "FullyQualifiedName~SmokeOneCommentOnSonnet"
```

Rules: [translation-pipeline.md](specs/translations/translation-pipeline.md).

### Discord canary — testing bot required, manual runs only

`ExplorationTests/DiscordCanary/` posts the sample Components V2 score cards to the owner's private lab channel with the **testing** bot and reads them back over REST — catching what component tests can't: Discord API contract drift, emoji-id resolution, and token/permission validity. It is the one exploration test that **writes** to a remote by design (the owner's own lab channel). **Run it manually when a change touches Discord or Communities code.** Messages are left in the channel on purpose: it doubles as a visual gallery of what the cards looked like on every run.

Configuration (skips automatically when absent): `PIU_EXPLORE` naming `discord`, and `Discord:BotToken` + `DiscordTest:CanaryChannelId` in the shared AppHost user-secrets store, or `DISCORD_CANARY_TOKEN` / `DISCORD_CANARY_CHANNEL` environment variables. Then:

```sh
dotnet test ScoreTracker/ScoreTracker.ExplorationTests/ScoreTracker.ExplorationTests.csproj --filter "FullyQualifiedName~DiscordCanaryTests"
```

**Real-session showcase** (same folder): `RealSessionShowcaseTests` replays a real play session out of the **local development database** through the production pipeline — it picks the best-looking historical day from the player's records, computes honest highlight flags and folder lamps against today's data (Score Quality is skipped; a local database has no comparable-player cohort), stamps journal/highlight/milestone rows so the card's deep link opens that session on the Sessions page, and publishes the captured event on the real in-memory bus so the real CommunitySaga + renderer + testing bot produce the card. Use it to preview card-design changes with real data. It additionally needs `DiscordTest:ExampleConnectionString` (the local Aspire SQL database) in user-secrets, temporarily attaches the lab channel to the World community, hard-gates that no other Discord channel exists in that database before publishing, and detaches afterwards. It **mutates the local database** (demo session rows) — never point it anywhere but local dev.

```sh
dotnet test ScoreTracker/ScoreTracker.ExplorationTests/ScoreTracker.ExplorationTests.csproj --filter "FullyQualifiedName~RealSessionShowcaseTests"
```

### What CI runs

Every PR runs the fast suites (unit/component, API approval, bUnit components) on a Windows agent on [Azure Pipelines](https://dev.azure.com/joneccker/ScoreTracker). The integration and E2E suites run on parallel Linux agents with Docker when the change could break what they cover: a change to docs, skills, tools, the fast tests, the exploration tests or the AppHost runs neither, one to the web project alone runs E2E, and anything else runs both. A merge to `main` that changes code or tests runs all five, whatever it touched, because that build is the one that deploys. **The exploration workbench never runs in CI**: no `dotnet test` step names it, and its live-site and Discord tests are config-gated anyway (CI provisions no PIU account or Discord token, so they would skip). Scraper drift is caught by running the live-site probes locally when the scraper changes, not by the gate — a flaky real site must never be able to fail a PR. Merges to `main` that change code or tests also wait at a manual approval gate before deploying; one of only docs, skills or tools deploys nothing.

## Conventions

- **Frameworks**: xUnit + Moq (+ bUnit in `Tests.Components` only). Don't introduce other doubling libraries (FakeItEasy, NSubstitute, AutoFixture) without prior approval.
- **Naming**: test names describe *behavior*, not implementation — `ApproveClearsNeedsApprovalAndSnapshotsVerificationType`, not `CallsRepository`.
- **Builders**: construct test data with the fluent builders in `ScoreTracker.Tests/TestData/` (`UserBuilder`, `ChartBuilder`, …). Add a builder once you hand-construct the same type in two tests.
- **Clock seam**: never call `DateTime.Now` / `DateTimeOffset.UtcNow` in Application code or tests — inject `IDateTimeOffsetAccessor`, and in tests use `FakeDateTime.At(...)` from `TestHelpers/`.
- **Randomness seam**: inject `IRandomNumberGenerator`; never `Random.Shared` in Application code.
- **bUnit event seam**: a component test that asserts on the *result* of an event awaits the dispatch — `await element.ClickAsync(new MouseEventArgs())`, not `element.Click()`. The synchronous helpers post the event to the renderer's dispatcher and return without waiting for it, so under parallel load the assertion on the next line reads the pre-event render: no exception, a valid `blazor:onclick` in the markup, and the component's state simply not yet written. Ratcheted shrink-only by `BunitEventDispatchTests`; the suite's `ThreadPoolWarmup` keeps the un-converted backlog survivable but widens the window rather than closing it.
- **bUnit service seam**: a component test that needs a stubbed dependency adds a setup to the mock `ComponentTestBase` already registered (`Mediator`, `CurrentUser`), never a second registration of its own. bunit freezes its service provider the first time anything resolves from it — which a render does — so a later `Services.AddSingleton` throws `InvalidOperationException` rather than overriding, and the message points at the registration instead of at the render that closed the provider.
- **Coverage exclusions**: pure data shapes (commands, queries, events, records, exceptions, vertical `Contracts/` records) are marked `[ExcludeFromCodeCoverage]` so coverage reflects logic. Never exclude `Domain/Models`, `Domain/Services`, `Domain/ValueTypes`, or `Application/Handlers`.
- **A flaky test is broken.** Whoever meets a test that fails and then passes with nothing changed fixes it, in a commit of its own: find the cause, fix it, and prove it by forcing the failure. A rerun only tells you which kind it is.
- **Don't weaken assertions to make a change pass.** If an existing test looks wrong, isolate the test change from the behavior change and explain why.
