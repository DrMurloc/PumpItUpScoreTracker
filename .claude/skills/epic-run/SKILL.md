---
name: epic-run
description: How anything gets built here, from idea to live - product scoping, architecture, tickets and their specs, the run, the wrap-up, more rounds, going live. Use it for "let's scope X", "break this down", "send it", "run the epic", "pick the run back up", "make it live", an urgent fix (a run of one), or "review this PR".
argument-hint: "[an idea, an epic, a ticket or a pull request]"
---

# The epic run

| Stage | Who | What comes out | Before the next one |
|---|---|---|---|
| 1. Product scoping | the owner and you | `epic.md`, approved mocks | nothing open about what it does |
| 2. Architecture | you propose, the owner decides | an ADR when it's big; risky unknowns tried | the owner's yes |
| 3. Epic shape | you propose, the owner decides | tickets in order, their specs; what could stop the run, settled | "send it" |
| 4. The run | builders, a reviewer per pull request | each ticket built, hidden | every ticket built or skipped |
| 5. Wrap-up | two reviewers, a builder | what must be fixed, fixed | the owner merges, and tests it in production |
| 6. More rounds | the owner says what's missing | new tickets, same toggle: back to 3 | "make it live" |
| 7. Going live | you, then the owner | languages and docs; later the clean-up | tickets closed |

Stages 1 to 3 are in [scoping.md](scoping.md), and the owner gates each one. From "send it" on, nothing waits for them.

**Where it lives:** outside this repo, which is public: in the owner's Google Drive until there's Jira, so a session in the cloud reaches it too. The folder `PIU Scores tickets` holds the `Tickets` sheet, a row per ticket with its state and pull request, and a folder per epic: the scope (`epic.md` in these files), the ADR, a Doc per ticket, the run log, the wrap-up, and each ticket's spec part as a `.patch`. The mock stays in its artifact, which the scope links. A finished epic's folder moves to `Done`. Write a decision there when it's made; the chat gets compacted. An epic that isn't there yet is in `notes/epics/`, beside the main checkout on the owner's computer.

**Working from it:** the Docs are the originals, and builders and reviewers read files. So before a run, download the epic's folder to one outside the checkout, each Doc as `text/markdown`, with the mock's files beside it. During the run the log is a file, and Drive gets the ticket's row and the log once per ticket, in as few calls as it takes. If Drive edits ask the owner for permission, save them for the end: a run can't wait for an answer.

**The toggle:** whatever players would see as new sits behind one: a member of `FeatureToggle` that the first ticket adds, three at most at a time ([feature-toggles.md](../../../docs/specs/shell/feature-toggles.md)). Dark is nobody, Semi-Dark is the owner, Live is everyone. It starts Semi-Dark, and only the owner flips it, on `/Admin/Toggles`. It hides what players see, at the page, the menu, the widget or the post. Imports and changes to data aren't hidden.

## Working software

The contract is what we agreed: the ask, the acceptance criteria, the locked decisions and the reviewed spec. Wondering what people might want belongs before that. After it, anything new gets one question: **without it, would what we agreed fail for a real player, in production, if it were Live today?**

- **Yes:** do the smallest thing that makes it work, and say who hits it, doing what, with what data.
- **No:** drop it. Don't build it, ask about it, note it or file it. "Might want", "might confuse" and "might break" are a no.
- **Confusing** counts only when the page says something false or someone can't finish what we agreed.
- **A security hole, lost data or a change we can't undo** counts before anyone hits it.
- **If the contract itself is wrong,** ask once, fix the contract, then build. During a run, the question goes on the wrap-up ticket instead.
- **Done** means each criterion is proven on data like production's.

## The run

- **One builder per ticket** ([builder.md](builder.md)), in a worktree of its own, with one pull request into `main`. It plans its own work. The owner may ask for a second look at a plan; don't start one yourself.
- **Two tickets in flight, never more.** A ticket is in flight from its builder's start until its review's fixes are pushed. The next one starts when there's room and the pull request it builds on is open.
- **Each ticket builds on the one before,** so the last pull request holds them all. When one gets its fixes, wake the builder above it to merge them in before anything builds on that one.
- **Only the owner merges,** when they like, and the run never waits for it. A pull request opens as a draft. Mark it ready when its fixes are in and GitHub's checks are green, so nothing merges half done. The last one stays a draft until the wrap-up's fixes are in. Once one has merged, build from `main`.
- **One review per pull request** ([review.md](review.md), "Mid-run"). Pass on only what's on its send-back list, all at once, to the builder that built it, and check the fixes yourself. There's no second review. The last ticket goes straight to the final review.
- **Nobody stops to ask.** In doubt, take the simplest way that keeps to the ticket. A question that has to be answered before it goes live is a line in `wrap-up.md`. A ticket that can't be built is skipped, with the ones that need it. Keep rolling forward.
- **Never without a yes from before the run:** touching production, spending money, posting anything outside this repo, a change to stored data that can't be undone, an edit to `docs/ARCHITECTURE.md`, the architecture part of `CLAUDE.md` or the UX guidelines.
- **It ends early** when nothing left can be built, when the owner says hold on, or at 95% of the weekly limit (`mcp__ccd_session_mgmt__get_usage`, before starting an agent). Agents push what's finished, and the log says where each one stopped.
- **You'll be compacted, more than once.** Update `run-log.md` ([template](run-log.md)) after every step. After each compaction, read this file and the log again, then check the pull requests and your running agents before you act.

## The wrap-up

`wrap-up.md` starts with the first line that needs it, under three headings:

1. **Must be fixed:** who hits it, doing what, with what data, and the smallest fix.
2. **Only the owner can answer:** what keeps it from going live, with a recommendation.
3. **To run after the deploy.**

When the last ticket is built, the final review reads everything built in the epic. Then ask the working software question of each line under 1. Yes: the smallest fix. No: move the line to the end of the file, under "Dropped". Always fixed, without asking: security, lost data, what can't be undone, something live that got worse, and anything players would see that nobody asked for, which comes out.

One builder makes every fix on the last ticket's pull request, brings the specs back in line where they drifted, and runs all the test suites once ([builder.md](builder.md), "For the wrap-up"). **A fix that would add a feature or change the architecture waits for the owner:** it moves to heading 2, and if it's a security hole, the feature can't go Live before it's answered. The security reviewer checks its findings are closed.

**The report** opens with a numbered list of what the owner has to do: the pull requests, in the order to merge them, then what to run after the deploy. After that: what to try in production, once as the owner and once signed out, where nothing may look new; the calls the run made that a player would notice; how many lines were dropped; and any bug it came across that players already hit today. The questions come last, numbered, each with a recommendation. No ideas.

## Going live

On "make it live", one pull request deletes the epic's line in `WaitingForLanguages` (`LocalizationKeyTests`), which makes the check list every text with no language entry, and adds those to all nine, and corrects the docs the work made untrue. The words stay as approved. `docs/ARCHITECTURE.md`, the architecture part of `CLAUDE.md` and the UX guidelines are the owner's: propose the words, don't change them. Once that's deployed, the owner flips the toggle.

When the owner says it's done: one pull request takes the toggle out and moves the ADR to `docs/adr/archive/`. Then close the tickets, file the epic's folder with the finished ones, and remove the worktrees after a look at each.

## A run of one

An urgent fix, or any single ticket. Scope it in one message: what's wrong or wanted, what a player will see, what could stop it. Write its one ticket file. On "go", build it yourself, by [builder.md](builder.md). A fix to something live isn't hidden, so it brings its languages and its line in the spec; something new gets a toggle. One reviewer takes both final briefs. Fix what passes the question above, and report. No wrap-up ticket.
