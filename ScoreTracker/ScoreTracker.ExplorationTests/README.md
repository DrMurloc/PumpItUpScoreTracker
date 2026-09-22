# ScoreTracker.ExplorationTests

A **manual-only workbench**, not a test suite. It is named in no `azure-pipelines.yml`
`dotnet test` step, so it never runs in CI, and it is excluded from Sonar analysis. It builds
with the solution only so the compiler keeps it honest against the code it pokes at.

## What it's for

A sanctioned place to:

- **Crawl live pages** — `phoenix.piugame.com` (the real PIU site) through the app's own
  `PiuGameApi`, so exploration uses the same parser production does.
- **Download files** — jackets, avatars, score screenshots — to a scratch location for
  inspection or as fixtures for a later feature.
- **Try formulas against real data/images/files** — reconcile a rating/pumbility formula against
  mirrored boards, and (soon) run OCR experiments against real score-screen images.

## The rules

- **Read-only by default.** A test here issues GETs and computes; it does not POST, PUT, DELETE,
  or otherwise mutate a remote system **unless the owner explicitly asks for that run to mutate.**
  The one standing exception is the Discord canary, which posts sample cards to the owner's own
  lab channel by design (`[DiscordCanaryFact]`, manual-only).
- **Manual only.** Every test is gated behind a config check (`[LiveSiteFact]`,
  `[DiscordCanaryFact]`, `[SessionShowcaseFact]`) and **skips** when the credentials/channel
  aren't configured — which is always in CI. Nothing here is a feature test; a formula that must
  be guaranteed belongs in `ScoreTracker.Tests` (unit) or `ScoreTracker.Tests.Integration`
  (real DB).

## Running it

Configure the shared AppHost user-secrets store once (or the env vars), then run by path:

```
# PIU live-site probes (LiveSite/)
dotnet user-secrets set "PiuTest:Username" "..." --project ScoreTracker/ScoreTracker.AppHost
dotnet user-secrets set "PiuTest:Password" "..." --project ScoreTracker/ScoreTracker.AppHost
#   or PIU_TEST_USERNAME / PIU_TEST_PASSWORD env vars

# Discord canary (DiscordCanary/)
dotnet user-secrets set "Discord:BotToken" "..." --project ScoreTracker/ScoreTracker.AppHost
dotnet user-secrets set "DiscordTest:CanaryChannelId" "..." --project ScoreTracker/ScoreTracker.AppHost
#   or DISCORD_CANARY_TOKEN / DISCORD_CANARY_CHANNEL env vars

dotnet test ScoreTracker/ScoreTracker.ExplorationTests/ScoreTracker.ExplorationTests.csproj \
  --filter "FullyQualifiedName~PiuGameLiveSiteTests"
```

Without credentials configured, every test skips — the assembly is inert.

## Catalog probes (`Catalog/`)

Checks against a **real, populated catalog** — the owner's prod-synced local Aspire database or a
read replica. `TitleChartResolutionProbeTests` asserts every chart-specific title in both title
lists resolves to a chart that exists; a title naming a song the way the official requirement page
abbreviates it matches nothing and stays frozen at zero forever without erroring. Read-only
SELECTs, and gated like the rest — CI's database is a migrated empty schema, where every title
would fail for the wrong reason.

```sh
dotnet user-secrets set "CatalogProbe:ConnectionString" "Server=127.0.0.1,14330;Database=ScoreTracker;User Id=sa;Password=...;TrustServerCertificate=true" \
  --project ScoreTracker/ScoreTracker.AppHost
#   or the SCORETRACKER_CATALOG_CONNECTION env var

dotnet test ScoreTracker/ScoreTracker.ExplorationTests/ScoreTracker.ExplorationTests.csproj \
  --filter "FullyQualifiedName~TitleChartResolutionProbe"
```

## PUMBILITY projection harness (`Pumbility/`)

The measurement behind `docs/design/pumbility-overhaul.md` §4.8, against the same populated
database as the catalog probes (same secret, same gate). `Phoenix2_launch_backtest_…` runs the
shipping projector for every Phoenix 2 player on every chart they hold a Phoenix 2 score on — their
own scores never enter their own peer group — and compares against the score they actually hold:
bias, MAE, how often an SS call was right, coverage, split by chart origin and type.
`One_players_list_…` prints one account's "What to play next" with the peer group behind each
type (`PumbilityProbe:UserId` secret or `SCORETRACKER_PUMBILITY_PROBE_USER`, else the first Phoenix
2 player). `The_estimator_and_the_harness_agree_…` is the pin — it needs no database and always
runs. Read-only. Run it after touching `PeerEstimator`, `ScoreProjector`, the peer definition, or
the Phoenix 2 pricing.

```sh
dotnet test ScoreTracker/ScoreTracker.ExplorationTests/ScoreTracker.ExplorationTests.csproj \
  --filter "FullyQualifiedName~PumbilityProjection"
```

`PumbilityPeerPoolProbeTests` is the round-five measurement (design doc §4.9): one account's
PUMBILITY peers' pools, cross-folder — the slot-weighted prevalence beside the plain hold count and
the raw value sum, the peers' median and quartile spread per chart with the five variability bands
on raw and log widths, the viewer's overlay (their own pool against the band's top fifty, what
they alone hold), what the target list would hold from the same evidence against the shipping
list, and how many of its carried Phoenix 1 rows no peer holds. Same gate, same user setting;
`SCORETRACKER_PROBE_OUT` names a directory to drop `peers-<Type>.json` into — the export the
page mock was drawn from. Read-only.

```sh
dotnet test ScoreTracker/ScoreTracker.ExplorationTests/ScoreTracker.ExplorationTests.csproj   --filter "FullyQualifiedName~PumbilityPeerPool"
```

`SeasonFormulaProbeTests` is the season-formula sanity check (`docs/design/seasons.md` §14, riding
slice 1c): every Phoenix 2 player's all-time pool priced under the candidate season formula — the
official one with the continuous grade scale on and a Perfect Game at 1.505 — against the official
number: the rank under each, how many places moved and the largest move, the rank correlation, the
gain per player, what share of a full pool its SSS+-or-better entries hold and what the extension past
SSS+ alone is worth (the "SSS+s become the meta" number), with the same summary for one, five and ten
rungs beside the chosen half. The candidate is built inside the probe until slice 1c ships the
factory. Same gate. Read-only.

```sh
dotnet test ScoreTracker/ScoreTracker.ExplorationTests/ScoreTracker.ExplorationTests.csproj   --filter "FullyQualifiedName~SeasonFormulaProbe"
```
