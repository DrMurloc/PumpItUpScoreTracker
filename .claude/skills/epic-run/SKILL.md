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
| 5. Wrap-up | two reviewers, a tester, a builder | what must be fixed, fixed; then one last round of small things | the owner merges, and tests it in production |
| 6. More rounds | the owner says what's missing | new tickets, same toggle: back to 3 | "make it live" |
| 7. Going live | you, then the owner | docs; later the clean-up | tickets closed |

Stages 1 to 3 are in [scoping.md](scoping.md), and the owner gates each one. From "send it" on, nothing waits for them.

**Where it lives:** outside this repo, which is public: `notes/epics/<epic>/`, in the `notes` folder beside the main checkout, and `notes/done/` once it's finished. An epic's folder holds `epic.md`, a file per ticket, the approved mocks and their languages, the ADR, the specs until a ticket carries them in, `run-log.md` and `wrap-up.md`. Write a decision there when it's made. In a cloud session, read [cloud.md](cloud.md) before anything else.

**The toggle:** not every change gets one: the owner decides that during scoping. It's a member of `FeatureToggle` that the first ticket adds, one for each effort ([feature-toggles.md](../../../docs/specs/shell/feature-toggles.md)). Dark is nobody, Semi-Dark is the owner, Live is everyone. It starts Semi-Dark, and only the owner flips it, on `/Admin/Toggles`. It hides what players see, at the page, the menu, the widget or the post. Imports and changes to data aren't hidden.

## Working software

The contract is what we agreed: the tickets' requirements, the ADR and the mocks. Wondering what people might want belongs before that. After it, anything new gets one question: **without it, would what we agreed fail for a real player, in production, if it were Live today?**

- **Yes:** do the smallest thing that makes it work, and say who hits it, doing what, with what data.
- **No:** drop it. Don't build it, ask about it, note it or file it. "Might want", "might confuse" and "might break" are a no.
- **Confusing** counts only when the page says something false or someone can't finish what we agreed.
- **A security hole, lost data or a change we can't undo** counts before anyone hits it.
- **If the contract itself is wrong,** ask once, fix the contract, then build. During a run, never change it without the owner's sign-off: the question goes on the wrap-up ticket.
- **Use real data** to confirm a suspected bug or a complex change. Most questions about it are settled in scoping.

## The run

- **One builder per ticket** ([builder.md](builder.md)), in a worktree of its own, with one pull request into `main`. It plans its own work. An epic's own brief or handbook adds what the epic needs, never more slow tests.
- **Two tickets in flight, never more.** A ticket is in flight from its builder's start until its review's fixes are pushed. The next one starts when there's room and the pull request it builds on is open.
- **Each ticket builds on the one before,** so the last pull request holds them all. When one gets its fixes, wake the builder above it to merge them in before anything builds on that one.
- **The nine language files change once in a run,** in the last ticket's last commit.
- **Only the owner merges,** when they like, and the run never waits for it. Once one has merged, build from `main`.
- **Nothing builds a pull request,** only `main`, so there are no checks to wait for. Its builder has run the tests its change touches, and the review starts as soon as it opens. When a merge turns `main` red, what the owner sends back goes to the builder at once.
- **One review per pull request** ([review.md](review.md), "Mid-run"). Pass on only what's on its send-back list, all at once, to the builder that built it, and check the fixes yourself. There's no second review. The last ticket goes straight to the final review.
- **Nobody stops to ask.** In doubt, take the simplest way that keeps to the ticket. A question that has to be answered before it goes live is a line in `wrap-up.md`. A ticket that can't be built is skipped, with the ones that need it. Keep rolling forward.
- **Never without a yes from before the run:** touching production, spending money, posting anything outside this repo, or a change to stored data that can't be undone.
- **It ends early** when nothing left can be built, or when the owner says hold on. Agents push what's finished, and the log says where each one stopped.
- **You'll be compacted, more than once.** Update `run-log.md` ([template](run-log.md)) after every step. After each compaction, read this file and the log again, then check the pull requests and your running agents before you act.

## The wrap-up

`wrap-up.md` starts with the first line that needs it, under four headings:

1. **Must be fixed:** who hits it, doing what, with what data, and the smallest fix.
2. **Only the owner can answer:** what keeps it from going live, with a recommendation.
3. **To check on real data:** what a run in the cloud couldn't, with the page or the query, and what it should show.
4. **To run after the deploy.**

When the last ticket is built, the final review reads everything built in the epic, and a tester runs the site and clicks through it, in every language ([review.md](review.md), "Final"). Then ask the working software question of each line under 1. Yes: the smallest fix. No: move the line to the end of the file, under "Dropped". Always fixed, without asking: security, lost data, what can't be undone, something live that got worse, and anything short of the contract or beyond it.

One builder makes every fix on the last ticket's pull request, and brings the specs back in line where they drifted ([builder.md](builder.md), "For the wrap-up"). It's ready when both slow suites have passed, whole, with the fixes and the newest `main` in it. **A fix that would add a feature or change the architecture waits for the owner:** it moves to heading 2, and if it's a security hole, the feature can't go Live before it's answered. The security reviewer checks its findings are closed.

**The report** comes after the last round. It opens with a numbered list of what the owner has to do: the pull requests, in the order to merge them, then what to run after the deploy. After that: what to try in production, once as the owner and once signed out, where nothing may look new; the calls the run made that a player would notice; how many lines were dropped; and any bug it came across that players already hit before the run, unless the run or its last round fixed it. Those bugs go on the wrap-up and nowhere else. The questions come last, numbered, each with a recommendation. No ideas.

## The last round

Once the wrap-up's fixes are in, go once through what's left on `wrap-up.md`: the lines under "Dropped", and the bugs players already hit before the run. Nobody looks for more. A line goes in when **one** of these is true:

1. **It's small:** the reviewer only has to see that it does what it says, and that nothing was made up.
2. **It's plainly broken:** no player would say it works as intended. "Might" is still a no.
3. **It only makes a doc match what's built.**
4. **It only touches what helps us build and check,** such as a flaky test.

**It stays out** when it needs an answer from the owner or a change to stored data, when another feature shows what it changes, or when the owner has the page in mind for an overhaul. That's how fixing one old bug makes two new ones. A fix that grows on the way comes out again, and its line says why.

- **One builder, one pull request, a commit for each line,** with the spec lines it makes untrue. Then one review ([review.md](review.md), "The last round").
- **What the review sends back is fixed or taken out,** and that's the end. Whatever anybody finds on the way goes on the wrap-up for the owner. There's never a second round.

## Going live

On "make it live", one pull request corrects the docs the work made untrue. The words stay as approved, and their languages came in with the last ticket. Once that's deployed, the owner flips the toggle.

When the owner says it's done: one pull request takes the toggle out. Then close the tickets, file the epic's folder with the finished ones, and remove the worktrees after a look at each.

## A run of one

An urgent fix, or any single ticket. Scope it in one message: what's wrong or wanted, what a player will see, what could stop it. Write its one ticket file. On "go", build it yourself, by [builder.md](builder.md). A fix to something live isn't hidden, so it brings its line in the spec. One reviewer takes all three final briefs. Fix what passes the question above, run both slow suites whole if code changed, and report. No wrap-up ticket.
