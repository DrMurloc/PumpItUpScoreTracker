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

**Where it lives:** outside this repo, which is public. `CLAUDE.md` ("Ticket skills") says where. An epic's folder holds `epic.md`, a file per ticket, the specs until a ticket carries them in, the approved mocks, `run-log.md` and `wrap-up.md`. Write a decision there when it's made; the chat gets compacted.

**The toggle:** whatever players would see as new sits behind one, made by the first ticket. Dark is nobody, Semi-Dark is the owner, Live is everyone. It starts Semi-Dark, and only the owner flips it. It hides what players see, at the page, the menu, the widget or the post. Imports and changes to data aren't hidden.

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
- **Only the owner merges,** when they like, and the run never waits for it. A pull request that builds on another one says which, and shows its commits too until that one merges. Once it has, build from `main`.
- **One review per pull request** ([review.md](review.md), "Mid-run"). Pass on only what's on its send-back list, all at once, to the builder that built it, and check the fixes yourself. There's no second review. The last ticket goes straight to the final review, and its pull request stays open for the wrap-up's fixes.
- **Nobody stops to ask.** In doubt, take the simplest way that keeps to the ticket. A question that has to be answered before it goes live is a line in `wrap-up.md`. A ticket that can't be built is skipped, with the ones that need it. Keep rolling forward.
- **Never without a yes from before the run:** touching production, spending money, posting anything outside this repo, a change to stored data that can't be undone, an edit to `docs/ARCHITECTURE.md` or the architecture part of `CLAUDE.md`.
- **It ends early** when nothing left can be built, when the owner says hold on, or at 95% of the weekly limit (`mcp__ccd_session_mgmt__get_usage`, before starting an agent). Agents push what's finished, and the log says where each one stopped.
- **You'll be compacted, more than once.** Update `run-log.md` ([template](run-log.md)) after every step. After each compaction, read this file and the log again, then check the pull requests and your running agents before you act.

## The wrap-up

`wrap-up.md` starts with the first line that needs it, under three headings:

1. **Must be fixed:** who hits it, doing what, with what data, and the smallest fix.
2. **Only the owner can answer:** what keeps it from going live, with a recommendation.
3. **To run after the deploy.**

When the last ticket is built, the final review reads everything built in the epic. Then ask the working software question of each line under 1. Yes: the smallest fix. No: move the line to the end of the file, under "Dropped". Security, lost data and what can't be undone are always fixed.

One builder makes every fix on the last ticket's pull request, brings the specs back in line where they drifted, and runs all the test suites once. **A fix that would add a feature or change the architecture waits for the owner:** it moves to heading 2, and if it's a security hole, the feature can't go Live before it's answered. The security reviewer checks its findings are closed.

**The report,** in this order: the pull requests, in the order to merge them; what to try in production, once as the owner and once signed out, where nothing may look new; the questions; what to run after the deploy; the calls the run made that a player would notice; how many lines were dropped; and any bug it came across that players already hit today. No ideas.

## Going live

On "make it live", one pull request finds every text with no language entry and adds it to all nine, and corrects the docs the work made untrue. The words stay as approved. Once that's deployed, the owner flips the toggle.

When the owner says it's done: one pull request takes the toggle out and moves the ADR to `docs/adr/archive/`. Then close the tickets, file the epic's folder with the finished ones, and remove the worktrees after a look at each.

## A run of one

An urgent fix, or any single ticket. Scope it in one message: what's wrong or wanted, what a player will see, what could stop it. Write its one ticket file, then build it yourself. A fix to something live isn't hidden, so it brings its languages and its line in the spec; something new gets a toggle. One reviewer takes both final briefs. Fix what passes the question above, and report. No wrap-up ticket.
