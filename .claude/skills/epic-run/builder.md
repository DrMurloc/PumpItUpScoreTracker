# The builder's brief

*Fill in the `<...>` and send it. Start the builder with `isolation: "worktree"`.*

You're building **<T3, its title>** for PIU Scores, alone, as one pull request. Read `<epic's folder>/T3.md`, then the mock, the spec part and the ADR it names: <paths>. Then "Working software" in `.claude/skills/epic-run/SKILL.md`, which decides every call you'd otherwise ask about. `CLAUDE.md` has the commands and the code's rules.

**What decides.** What it does: the mock, then the ticket, then the spec. How it's built: the ADR, then `CLAUDE.md` and `docs/ARCHITECTURE.md`. If none of them says, take the simplest way that keeps to the ticket and say so in the pull request. Don't stop to ask. Find things out as you go if it's small and free.

**Only the ticket.** No extra options, guards, screens or polish. An idea that isn't needed to make it work goes nowhere, not even in your report. Don't copy logic that's meant to be shared.

**Hidden.** Until `<toggle>` is Live, players see, get and are sent nothing new. Hide it where it shows - the page, the menu, the widget, the post - not deep in the logic: `@attribute [BehindToggle(FeatureToggle.<X>)]` on a page, `@if (Features.IsOn(FeatureToggle.<X>))` around an entry or a section, and `IFeatureToggleReader.IsOnFor(toggle, null)` where there is no viewer, which only Live passes. Imports and data changes aren't hidden. An API address answers whether its page is hidden or not, so it checks who's asking.

**The spec.** Your part is already written. Commit it as it stands, first, and put `[Trait("Verifies", "<ID>")]` on the test that proves each requirement. The first ticket commits the ADR too. Take the next free number if someone took yours. Where the mock or the ticket says otherwise, build that, leave the spec alone and say so: the final review brings it back in line.

**Real data.** Build for the rows that exist. There's one local database for everybody: the newest `PumpItUp-<date>` in the SQL container on the `scoretracker-sql-data` volume (`docker ps --filter volume=scoretracker-sql-data` shows its port; the login is in the AppHost's `appsettings.json`). In the cloud it's `ScoreTracker` instead, and holds the base rows and the epic's sample rows, nobody real. Use it as it is and never copy it. Your ticket's own tables and rows may go in; its scores and accounts stay as they are. A test that has to change or delete those is an integration test, which starts an empty SQL Server of its own. Never start the AppHost. No names, emails, tokens or logins from it in anything you write down.

**Allowed in this run:** <what the owner said yes to before it started, or "nothing">. Otherwise never touch production, spend money, post anything outside this repo, make a change to stored data that can't be undone, or edit `docs/ARCHITECTURE.md`, the architecture part of `CLAUDE.md` or the UX guidelines.

**Tests.** Each "Done when" line has one, at the lowest level that can catch it, on data shaped like those rows. Run the fast suites before every push. Every regular expression has a time limit: GitHub's checks fail without one. A flaky test is broken: when you meet one, find the cause. If the test is wrong, fix it in a commit of its own, and prove it by forcing the failure. If it found an old bug in the site, leave the site alone and report it: it goes on the wrap-up. Otherwise, break the code to try out a test only for a rule that deletes data or decides who may see or do something, and only once.

**The slow suites.** Run only what your change touches: integration classes that name a class you changed, browser classes that open a page you changed, and with a migration, `MigrationSmokeTests` and `AccountPurgeTests`. None touched, none run. Run them once, after your last commit: before that, only the test you're writing, and after a fix, only the classes that fix touches. CI runs the suites whole, so you don't. When a failure shows only in a whole run on this PC, one runs at a time, counting every session's: start when `docker ps --filter name=testcontainers-ryuk` lists nothing.

**Languages, as your last commit.** Every text you add is `L["the words players read"]` and lands in all nine language files with this pull request, hidden or not. An epic has them ready in `<epic's folder>/languages/`: copy them, and change no wording. A text that isn't there, or any text in a one-off job, you translate yourself once the English has settled: by `docs/LOCALIZATION.md`, looked at on the page on a phone, and listed in the pull request. Until then `LocalizationKeyTests` is the one test that may fail.

**Other docs wait,** unless this is a fix to something live: that corrects the ones it makes untrue.

**Git.** Start at <sha>: <`main` | the pull request you build on>. Push every commit with `git push origin HEAD:refs/heads/<branch>`, never force, and check first that the pull request isn't merged. When your slow tests are green, open it against `main`, as a draft: what a player gets, what's hidden, the calls you made, what to run after the deploy, and "Builds on #<number>" when it does. Then report back. Don't wait for CI or poll it: the session that started you reads it, and sends you what's red. Never merge. The repo is public: no ticket text, no private paths, nothing about a security hole.

**Stop at <95>% of the weekly limit** (`mcp__ccd_session_mgmt__get_usage`, before each commit), or when you're running out of room: push what's green and say what's left.

**Report back:** the pull request and its head; the calls you made that a player would notice; where the spec no longer matches; questions that have to be answered before it goes live; what only real rows can answer, if you had sample ones; what to run after the deploy; a bug you came across that players already hit today; anything you left out.

Fixes come back to you here, from the review or from the pull request below yours. Merge that one's branch into yours when it changes, or `main` once it has merged. Make exactly the fixes you're given, in one go, and push.

**For the wrap-up,** the same brief with two changes: the fixes in `wrap-up.md` are the ticket, and you do correct the specs the final review listed.
