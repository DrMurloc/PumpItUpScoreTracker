# How to test it

**Prove each thing once, at the level of whatever could break it.** If a lower test would already fail, don't write a
higher one. That the lower one uses fakes is no reason: they all do. Two lower tests that prove it together count.

Ask who does the thing you're proving:

| Who does it | Where the test goes | Docker |
|---|---|---|
| C# alone: a value in, an answer out | `ScoreTracker.Tests/DomainTests` | no |
| A handler or a saga, once its mocked ports have answered: what it decides, saves and publishes | `ScoreTracker.Tests/ApplicationTests` | no |
| The code's own shape | `ScoreTracker.Tests/ArchitectureTests` | no |
| A public endpoint: its exact JSON. A failure means tools that use it would break | `ScoreTracker.Tests.Api` | no |
| A page or a component: what it draws and hands to the browser, what it asks for, where it sends the reader | `ScoreTracker.Tests.Components`, with bUnit: the whole page, with its real children | no |
| SQL Server, or another vertical over the bus: the rows, a migration, how many statements | `ScoreTracker.Tests.Integration`: a repository, or a real handler on real repositories | yes |
| The running site, in its answer to one request: status, a redirect or a refusal no page decides, cookies, headers, the head, the statements that request takes | `ScoreTracker.Tests.E2E`, with an `HttpClient` and no page, like `NonComponentEndpointTests` | yes |
| A script, or the browser itself: a key, a finger, a width, the focus, a lost line | `ScoreTracker.Tests.E2E/Storybook`, on made-up data | no |
| Production, once it's deployed: it's up, on the new build, and what matters answers | `ScoreTracker.Tests.Production`, against the live site | no |

- **If two of them do it, each gets its own test.** A "Done when" line about a page usually splits this way.
- **A page gets no browser test of its own.** Eight journeys go through the whole site in a browser: the first sign-in
  with PIUGAME, importing, uploading a CSV, recording a score onto a board, asking for deletion and stopping it, merging
  two accounts and undoing it, switching mix and language, and a toggle the owner flips. Another one is the owner's
  question.
- **Production gets a few questions after each deploy,** never more than fifteen: a new one replaces one. They read and
  never save, and only `main`'s pipeline asks them. By hand: `SITE=<address> dotnet test ScoreTracker/ScoreTracker.Tests.Production`.
- **How a page looks beside its mock gets no test.** The tester at the end of an epic looks.

The folder says what kind of test it is. The one trait a test carries is `[Trait("Verifies", "<ID>")]`, for the requirement
it proves ([SPECS.md](SPECS.md#tests-name-what-they-verify)).

## Running the tests

The commands are in [CLAUDE.md](../CLAUDE.md#commands).

- **Nothing builds a pull request.** `main` is the first to run everything, so what you skip breaks there, for everybody.
- **Before every pull request:** the three fast suites, whole, and from the two slow ones the tests that cover what you
  touched. The first slow run downloads SQL Server and a browser.
- **A slow test you wrote or changed passes ten times in a row** before its pull request opens:
  `for i in {1..10}; do dotnet test <project> --no-build --filter "FullyQualifiedName~ThatTest" || break; done`. One of
  the storybook's also passes three times on a busy core, with `tools/ComponentLibrary/one-core.ps1` on Windows: `main`'s
  machines have two cores, and that's where they fail.
- **Both slow suites run whole** at the end of an epic's run, before its last pull request is ready, and on `main`.
- **Never believe `--no-build` after a failed build.** It runs the last build that worked, and it's green.
- **A component suite that takes three times as long as usual** is a busy PC, not a bug.
- **A flaky test is broken.** Whoever meets a test that fails and then passes with nothing changed fixes it, in a commit of
  its own. First find out whose fault it is: one known cause in four was a real bug in the site. If it's the test's, and a
  lower one would catch the same, write that one and delete this one. If it belongs where it is, fix the cause, and prove
  it by forcing the failure. No cause found: it goes on the wrap-up, and only the owner deletes it. Never a skip, a
  quarantine, or a rerun until it's green.

## Writing one

- **Mock the ports, never the thing you're testing.** xUnit and Moq, and no other mocking library. SQL Server is never
  faked, with an in-memory provider or with SQLite.
- **A handler's test** builds the real handler on mocked ports, `IBus` among them, calls `Handle`, checks what comes back,
  and uses `Verify` for what it saved and published. A test that needs a message really delivered can run the in-memory
  bus: it's the one production runs.
  [CreateUserHandlerTests](../ScoreTracker/ScoreTracker.Tests/ApplicationTests/CreateUserHandlerTests.cs) is the one to
  copy.
- **The name says what happens,** not what's called: `ApproveClearsNeedsApproval`, not `CallsRepository`.
- **Data comes from the builders** in `ScoreTracker.Tests/TestData/`. Building the same type by hand twice means it needs
  one.
- **Time comes from `IDateTimeOffsetAccessor`,** never the clock itself (`NoAmbientClockTests`), and a test sets it with
  `FakeDateTime.At(...)`. Chance comes from `IRandomNumberGenerator`, never `Random`, and no test checks that one.
- **Never loosen a check to make a change pass.** When an old test looks wrong, change it on its own and say why.
- **Left out of coverage,** with `[ExcludeFromCodeCoverage]`: commands, queries, events, records and exceptions. Never the
  domain's models, services and value types, or a handler.

**In a component test:**

- Await the click: `await button.ClickAsync(new MouseEventArgs())`, never `button.Click()`, which returns before the page
  has changed (`BunitEventDispatchTests`).
- Add your setup to the mock `ComponentTestBase` already registered. Once anything has rendered, registering another one
  fails, and the message blames the wrong line.

**In a browser test:**

- In the storybook it's about a part of the library or a script of the site, never a page. One test for each behaviour, not
  for each part that has it. In Chrome, and in Safari too only for the focus, Escape and Back, scrolling, sizes and the
  browser's own lists.
- Wait for a state, never for a time. The limit on a wait may be long.
- On the whole site nothing is mocked. The PIU site is faked at the wire, from saved pages, and data goes in as SQL. Only
  file upload is a fake, so no browser test proves a real one.
- Seed a chart before expecting the home page. On an empty database it opens, then moves on to the setup page a moment
  later, so a check can pass here and fail in CI. World and the country communities don't exist until a player's profile is
  saved, either.
- Don't measure anything that holds a jacket: jackets never load there, so its size is wrong.
- A check for script errors names the ones it looks for, and prints the full text of what it caught.

**A new architecture test** starts with nothing breaking it, finds its files through `SourceTree`, and explains its own
rule. It's never removed.

## The exploration workbench

`ScoreTracker.ExplorationTests` talks to real systems, read-only unless the owner says otherwise. CI never runs it, and
nothing in it is a promise. Every probe skips by itself until its keys are set, and one that spends, posts or signs in also
waits for `PIU_EXPLORE` to name its area. A skipped probe says what it's missing. **Ask the owner before running one that
costs money or posts.**

| After changing | Run | Area to name | What it does |
|---|---|---|---|
| Discord or Communities code | `DiscordCanaryTests` | `discord` | Posts sample cards to the owner's test channel |
| A session card's look | `RealSessionShowcaseTests` | `discord` | Posts a real session, and **writes to the database it's given: only ever a local one** |
| The code that reads the PIU site | `PiuGameLiveSiteTests` | `livesite` | Signs in with a real account and reads pages |
| A title's song, type or level | `TitleChartResolutionProbe` | none | Reads a full database |
| How a score is projected, who the peers are, or Phoenix 2's prices | `PumbilityProjection` | none | Reads a full database |
| The translation prompts | `SmokeOneCommentOnSonnet`, then `SweepThreeArmsOverTheCorpus` | `translations` | A couple of cents, then about $1.50 |

The probes that read a full database use the one in `CatalogProbe:ConnectionString`, or in
`SCORETRACKER_CATALOG_CONNECTION` when that's set. **That's also the way to production SQL,** when the owner says so: put
their read-only login (`AzureSql:ReadOnly*` in the AppHost's user-secrets) in the variable, inside the process that runs the
probe, and never print it.
