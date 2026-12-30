# How to test it

**Prove each thing once, at the level of whatever could break it.** If a lower test would already fail, don't write a
higher one.

| Who does it | Where the test goes | Docker |
|---|---|---|
| C# alone: a value in, an answer out | `ScoreTracker.Tests/DomainTests` | no |
| A handler or a saga, on mocked ports | `ScoreTracker.Tests/ApplicationTests` | no |
| The code's own shape | `ScoreTracker.Tests/ArchitectureTests` | no |
| A public endpoint: its exact JSON | `ScoreTracker.Tests.Api` | no |
| A page or a component: what it draws, asks for and opens | `ScoreTracker.Tests.Components`, with bUnit and its real children | no |
| SQL Server, or another vertical over the bus | `ScoreTracker.Tests.Integration` | yes |
| The running site's answer to one request: status, redirects, cookies, headers | `ScoreTracker.Tests.E2E`, with an `HttpClient`, like `NonComponentEndpointTests` | yes |
| A script, or the browser itself: a key, a finger, a width, the focus, a lost line | `ScoreTracker.Tests.E2E/Storybook`, on made-up data | no |
| Production, once it's deployed: it's up, and what matters answers | `ScoreTracker.Tests.Production` | no |

- **A page gets no browser test of its own.** A few journeys go through the whole site in a browser.
- **How a page looks gets no test.**
- Production's tests never save.

## Running the tests

- **Before every pull request:** the three fast suites, whole, and from the two slow ones the tests that cover what you
  touched.
- **A slow test you wrote or changed passes ten times in a row** before its pull request opens. One of the storybook's also
  passes three times with `tools/ComponentLibrary/one-core.ps1`.
- **A flaky test is broken.** Whoever meets one fixes it, in a commit of its own. Never a skip, a quarantine, or a rerun until
  it's green.

## Writing one

- **A handler's test:**
  [CreateUserHandlerTests](../ScoreTracker/ScoreTracker.Tests/ApplicationTests/CreateUserHandlerTests.cs) is the one to copy.
- **Data comes from the builders** in `ScoreTracker.Tests/TestData/`.
- **Chance comes from `IRandomNumberGenerator`,** never `Random`.
- **Never loosen a check to make a change pass.**
- **In a component test,** add your setup to the mock `ComponentTestBase` already registered.
- **In a browser test,** wait for a state, never for a time. In Chrome, and in Safari only where the two differ.

## The exploration workbench

**Ask the owner before running one that costs money or posts.**

| After changing | Run | What it does |
|---|---|---|
| Discord or Communities code | `DiscordCanaryTests` | Posts to the owner's test channel |
| A session card's look | `RealSessionShowcaseTests` | Posts, and **writes to the database it's given: only ever a local one** |
| The code that reads the PIU site | `PiuGameLiveSiteTests` | Signs in with a real account |
| A title's song, type or level | `TitleChartResolutionProbe` | Reads only |
| How a score is projected or priced | `PumbilityProjection` | Reads only |
| The translation prompts | `SmokeOneCommentOnSonnet`, then `SweepThreeArmsOverTheCorpus` | Cents, then about $1.50 |

**Production SQL,** when the owner says so: put their read-only login (`AzureSql:ReadOnly*` in the AppHost's user-secrets) in
`SCORETRACKER_CATALOG_CONNECTION`, inside the probe's own process, and never print it.
