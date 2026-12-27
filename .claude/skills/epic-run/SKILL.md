---
name: epic-run
description: How anything gets built here, from idea to live - product scoping, architecture, tickets and their specs, the run, the wrap-up, more rounds, going live. Use it for "let's scope X", "break this down", "send it", "run the epic", "pick the run back up", "check it on real data", "make it live", an urgent fix (a run of one), or "review this PR".
argument-hint: "[an idea, an epic, a ticket or a pull request]"
---

# The epic run

| Stage | Who | What comes out | Before the next one |
|---|---|---|---|
| 1. Product scoping | the owner and you | `epic.md`, approved mocks, then their languages | nothing open about what it does |
| 2. Architecture | you propose, the owner decides | an ADR when it's big; risky unknowns tried | the owner's yes |
| 3. Epic shape | you propose, the owner decides | tickets in order, their specs; what could stop the run, settled | "send it" |
| 4. The run | builders, a reviewer per pull request | each ticket built, hidden | every ticket built or skipped |
| 5. Wrap-up | two reviewers, a tester, a builder | what must be fixed, fixed | the owner merges, and tests it in production |
| 6. More rounds | the owner says what's missing | new tickets, same toggle: back to 3 | "make it live" |
| 7. Going live | you, then the owner | docs; later the clean-up | tickets closed |

Stages 1 to 3 are in [scoping.md](scoping.md), and the owner gates each one. From "send it" on, nothing waits for them.

**Where it lives:** outside this repo, which is public: `notes/epics/<epic>/`, in the `notes` folder beside the main checkout, and `notes/done/` once it's finished. An epic's folder holds `epic.md`, a file per ticket, the approved mocks and their languages, the specs and the ADR until a ticket carries them in, `run-log.md` and `wrap-up.md`. Write a decision there when it's made; the chat gets compacted. In a cloud session, read [cloud.md](cloud.md) before anything else.

**The toggle:** whatever players would see as new sits behind one: a member of `FeatureToggle` that the first ticket adds, one for each effort ([feature-toggles.md](../../../docs/specs/shell/feature-toggles.md)). Dark is nobody, Semi-Dark is the owner, Live is everyone. It starts Semi-Dark, and only the owner flips it, on `/Admin/Toggles`. It hides what players see, at the page, the menu, the widget or the post. Imports and changes to data aren't hidden.

## Working software

The contract is what we agreed: the ask, the acceptance criteria, the locked decisions and the reviewed spec. Wondering what people might want belongs before that. After it, anything new gets one question: **without it, would what we agreed fail for a real player, in production, if it were Live today?**

- **Yes:** do the smallest thing that makes it work, and say who hits it, doing what, with what data.
- **No:** drop it. Don't build it, ask about it, note it or file it. "Might want", "might confuse" and "might break" are a no.
- **Confusing** counts only when the page says something false or someone can't finish what we agreed.
- **A security hole, lost data or a change we can't undo** counts before anyone hits it.
- **If the contract itself is wrong,** ask once, fix the contract, then build. During a run, the question goes on the wrap-up ticket instead.
- **Use real data** to confirm a suspected bug or a complex change. Most questions about it are settled in scoping.

## The run

- **One builder per ticket** ([builder.md](builder.md)), in a worktree of its own, with one pull request into `main`. It plans its own work. The owner may ask for a second look at a plan; don't start one yourself. An epic's own brief or handbook adds what the epic needs, never more slow tests or a wait for CI.
- **Two tickets in flight, never more.** A ticket is in flight from its builder's start until its review's fixes are pushed. The next one starts when there's room and the pull request it builds on is open.
- **Each ticket builds on the one before,** so the last pull request holds them all. When one gets its fixes, wake the builder above it to merge them in before anything builds on that one.
- **The nine language files change once in a run,** in the last ticket's last commit, so epics in flight at the same time don't keep conflicting in them ([languages.md](languages.md), "Into the code, once").
- **Only the owner merges,** when they like, and the run never waits for it. A pull request opens as a draft. Mark it ready when its fixes are in and the tests its change touches pass here, so nothing merges half done. The last one stays a draft until the wrap-up's fixes are in. Once one has merged, build from `main`.
- **Nothing builds a pull request,** only `main`, so there are no checks to wait for. Its builder has run the tests its change touches, and the review starts as soon as it opens. When a merge turns `main` red, what the owner sends back goes to the builder at once.
- **One review per pull request** ([review.md](review.md), "Mid-run"). Pass on only what's on its send-back list, all at once, to the builder that built it, and check the fixes yourself. There's no second review. The last ticket goes straight to the final review.
- **Nobody stops to ask.** In doubt, take the simplest way that keeps to the ticket. A question that has to be answered before it goes live is a line in `wrap-up.md`. A ticket that can't be built is skipped, with the ones that need it. Keep rolling forward.
- **Never without a yes from before the run:** touching production, spending money, posting anything outside this repo, a change to stored data that can't be undone, an edit to `docs/ARCHITECTURE.md`, the architecture part of `CLAUDE.md` or the UX guidelines.
- **It ends early** when nothing left can be built, when the owner says hold on, or at 95% of the weekly limit (`mcp__ccd_session_mgmt__get_usage`, before starting an agent). Agents push what's finished, and the log says where each one stopped.
- **You'll be compacted, more than once.** Update `run-log.md` ([template](run-log.md)) after every step. After each compaction, read this file and the log again, then check the pull requests and your running agents before you act.

## The wrap-up

`wrap-up.md` starts with the first line that needs it, under four headings:

1. **Must be fixed:** who hits it, doing what, with what data, and the smallest fix.
2. **Only the owner can answer:** what keeps it from going live, with a recommendation.
3. **To check on real data:** what a run in the cloud couldn't, with the page or the query, and what it should show.
4. **To run after the deploy.**

When the last ticket is built, the final review reads everything built in the epic, and a tester runs the site and clicks through it, in every language ([review.md](review.md), "Final"). Nobody does that earlier. Then ask the working software question of each line under 1. Yes: the smallest fix. No: move the line to the end of the file, under "Dropped". Always fixed, without asking: security, lost data, what can't be undone, something live that got worse, and anything players would see that nobody asked for, which comes out.

One builder makes every fix on the last ticket's pull request, and brings the specs back in line where they drifted ([builder.md](builder.md), "For the wrap-up"). It's ready when both slow suites have passed here, whole, with the fixes and the newest `main` in it: nothing else runs them before the merge. **A fix that would add a feature or change the architecture waits for the owner:** it moves to heading 2, and if it's a security hole, the feature can't go Live before it's answered. The security reviewer checks its findings are closed.

**After a run in the cloud,** the last pull request stays a draft until a session on the owner's computer has gone through heading 3, once, on the local copy of production. What it finds gets the same question as any other line, and its fixes go on that pull request.

**The report** opens with a numbered list of what the owner has to do: the pull requests, in the order to merge them, then what to run after the deploy. After that: what to try in production, once as the owner and once signed out, where nothing may look new; the calls the run made that a player would notice; how many lines were dropped; and any bug it came across that players already hit before the run, unless the run itself fixes it. Those bugs go on the wrap-up and nowhere else: nobody brings one up in the chat, builds one, or offers to, unless the owner picks it. The questions come last, numbered, each with a recommendation. No ideas.

## Going live

On "make it live", one pull request corrects the docs the work made untrue. The words stay as approved, and their languages came in with the last ticket. An epic that still has a line in `WaitingForLanguages` (`LocalizationKeyTests`) gets them first, by [languages.md](languages.md), and the line goes. `docs/ARCHITECTURE.md`, the architecture part of `CLAUDE.md` and the UX guidelines are the owner's: propose the words, don't change them. Once that's deployed, the owner flips the toggle.

When the owner says it's done: one pull request takes the toggle out and moves the ADR to `docs/adr/archive/`. Then close the tickets, file the epic's folder with the finished ones, and remove the worktrees after a look at each.

## A run of one

An urgent fix, or any single ticket. Scope it in one message: what's wrong or wanted, what a player will see, what could stop it. Write its one ticket file. On "go", build it yourself, by [builder.md](builder.md). A fix to something live isn't hidden, so it brings its line in the spec; something new gets a toggle. The languages are the last commit. One reviewer takes all three final briefs. Fix what passes the question above, run both slow suites whole if code changed, and report. No wrap-up ticket.
