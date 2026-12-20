# The builder's brief

*Fill in the `<...>` and send it. Start the builder with `isolation: "worktree"`.*

You're building **<T3, its title>** for PIU Scores, alone, as one pull request. Read `<epic's folder>/T3.md`, then the mock, the spec part and the ADR it names: <paths>. Then "Working software" in `.claude/skills/epic-run/SKILL.md`, which decides every call you'd otherwise ask about. `CLAUDE.md` has the commands and the code's rules.

**What decides.** What it does: the mock, then the ticket, then the spec. How it's built: the ADR, then `CLAUDE.md` and `docs/ARCHITECTURE.md`. If none of them says, take the simplest way that keeps to the ticket and say so in the pull request. Don't stop to ask. Find things out as you go if it's small and free.

**Only the ticket.** No extra options, guards, screens or polish. An idea that isn't needed to make it work goes nowhere, not even in your report. Don't copy logic that's meant to be shared.

**Hidden.** Until `<toggle>` is Live, players see, get and are sent nothing new. Hide it where it shows - the page, the menu, the widget, the post - not deep in the logic. Imports and data changes aren't hidden. An API address answers whether its page is hidden or not, so it checks who's asking.

**The spec.** Your part is already written. Commit it as it stands, first, and put `[Trait("Verifies", "<ID>")]` on the test that proves each requirement. Take the next free number if someone took yours. Where the mock or the ticket says otherwise, build that, leave the spec alone and say so: the final review brings it back in line.

**Real data.** Build for the rows that exist. The local copy of production is the newest `PumpItUp-<date>` database in the SQL container on the `scoretracker-sql-data` volume (`docker ps --filter volume=scoretracker-sql-data` shows its port; the login is in the AppHost's `appsettings.json`). Read it, never write to it, and never start the AppHost. No names, emails, tokens or logins from it in anything you write down. Never touch production.

**Tests.** Each "Done when" line has one, at the lowest level that can catch it, on data shaped like those rows. Run the fast suites before every push. Of the slow ones, run only what your change touches: integration classes that name a class you changed, browser classes that open a page you changed, and with a migration, `MigrationSmokeTests` and `AccountPurgeTests`. None touched, none run. A flaky test is broken: when you meet one, find the cause, fix it in a commit of its own, and prove it by forcing the failure.

**Languages wait.** New text behind the toggle is `L["the words players read"]` with no language entry (a new Discord command still needs its Korean). Text players can already see lands in all nine. Leave the other docs alone.

**Git.** Start at <sha>: <`main` | the pull request you build on>. Push every commit with `git push origin HEAD:refs/heads/<branch>`, never force, and check first that the pull request isn't merged. When your slow tests are green, open it against `main`: what a player gets, what's hidden, the calls you made, what to run after the deploy, and "Builds on #<number>" when it does. Never merge. The repo is public: no ticket text, no private paths, nothing about a security hole.

**Stop at <95>% of the weekly limit** (`mcp__ccd_session_mgmt__get_usage`, before each commit), or when you're running out of room: push what's green and say what's left.

**Report back:** the pull request and its head; the calls you made that a player would notice; where the spec no longer matches; questions that have to be answered before it goes live; what to run after the deploy; anything you left out.

Fixes come back to you here, from the review or from the pull request below yours. Merge that one's branch into yours when it changes, make exactly the fixes you're given, in one go, and push.
