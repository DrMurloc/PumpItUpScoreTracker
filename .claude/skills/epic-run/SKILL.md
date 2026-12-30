---
name: epic-run
description: How anything gets built here, from idea to live. Use it for "let's scope X", "break this down", "send it", "run the epic", "pick the run back up", "make it live", an urgent fix, or "review this PR".
argument-hint: "[an idea, an epic, a ticket or a pull request]"
---

# From idea to live

**The contract is the tickets' requirements, the ADR and the mocks.** Build that, no less and no more. Anything short of it or beyond it goes back from the reviewer to the builder, or else in the wrap-up ticket. Claude never changes the contract during a run without the owner's sign-off.

**Build working software.** What we agreed on has to work in production, for real users. Leave out fixes for what might break or might confuse someone. Security problems always get fixed.

**Prefer the simple fix,** in the code and in these instructions. Change or remove what went wrong before adding anything.

An urgent fix is the same run with one ticket.

## 1. Scope

- Settle what we're building before anything else.
- The owner decides whether it gets a toggle.
- Find the unknowns now. Read production through the exploration tests, `az` and Clarity.
- Ask now whatever could stop the run later, as a numbered list at the end of a reply.

## 2. Mocks, when the screen changes

- Several agents each mock a different angle. The owner picks, and one final mock combines the picks.
- A mock looks like the finished product. It includes a phone (390 by 844), an unfolded phone (750 by 740) and a desktop.
- Once it's approved, agents write its texts in the nine languages, at about the same length.

## 3. Architecture

- For a big change, propose an ADR. The owner approves it.
- **An ADR holds high-level technical decisions,** particularly changes to patterns or infrastructure, or how a larger effort fits into the codebase's architecture.
- It holds no feature details. The tickets hold the feature requirements.
- It doesn't prescribe low-level details, so it doesn't over-dictate to Claude.
- It isn't governance, and lasts as long as the ticket does. The codebase's docs never reference ADRs or tickets, but an ADR can result in a change to the docs.
- It's a technical contract that builders and reviewers must reference and hold to. Just like with feature decisions, what comes short of it or goes beyond it is sent back or goes in the wrap-up ticket.

## 4. Tickets

- Write the tickets and specs after the architecture.
- New shared components come first.
- Put everything a builder needs in the epic's folder: tickets, the ADR, mocks, translations, and any seed data beyond the base database.
- Show the owner the list, in order.

## 5. The run

- With a toggle, what people see goes behind it, one for the whole effort: Dark, Semi-Dark (only the owner) or Live. What's there today doesn't change until Live.
- Don't stop to ask. Questions go in the wrap-up ticket.
- Keep a run log that you could pick up from after compacting.
- Give each ticket its own builder and reviewer. At most two tickets are in progress at once.
- When in doubt, the mock wins, then the ticket, then the spec.
- Run only the slow tests that cover what changed. Fix a flaky test when you find it. Never wait for GitHub.
- Don't change production unless the owner allowed it before the run.

## 6. Review of each ticket

- Is everything the ticket asks for built? Does it work well enough to start the next one? With a toggle, is it behind it?
- Also send back what isn't safe to merge or build on. Other real problems go in the wrap-up ticket.

## 7. Final review and QA

- Put the translations in the code now, not earlier.
- Review everything the effort built, and correct the specs that drifted.
- Run all the tests once. The slow ones can run in the cloud.
- A QA agent runs the app on production-like data and clicks through it: the tickets, the mocks, the languages. It fixes what's plainly wrong, notes what could go either way, and brings back screenshots of what's new.

## 8. Wrap-up

- One ticket holds the questions and the real problems found, old bugs included. No ideas.
- The owner goes through it at the end. More rounds follow if it isn't ready to go live.

## 9. Going live

- With a toggle, the owner tests it in production on Semi-Dark. Tell them what's ready, what isn't behind the toggle, and what they have to click.
- Once it's Live, delete the toggle, the old version and dead code. Close the tickets and file the epic's folder.

## Facts

- **The epic's folder** is `notes/epics/<epic>/`, with `notes` beside the main checkout, and `notes/done/` once it's finished. Drive has the same folders in "PIU Scores tickets", and a Tickets sheet with every ticket's state.
- **Specs** wait in the epic's folder. Each ticket's pull request brings its own.
- **The database:** one for everybody, the newest `PumpItUp-<date>` ([HOW-TO-RUN.md](../../../docs/HOW-TO-RUN.md), last section). Never copy it. A ticket's own tables and rows may go in; scores and accounts stay as they are.
- **The app:** a PC runs one copy at a time.
- **A toggle in code:** `@attribute [BehindToggle(FeatureToggle.<X>)]` on a page, `Features.IsOn(FeatureToggle.<X>)` around a part of one, and `IFeatureToggleReader.IsOnFor(toggle, null)` where nobody's looking.
- **Slow tests:** a migration needs `MigrationSmokeTests` and `AccountPurgeTests`. A whole run on this PC starts when `docker ps --filter name=testcontainers-ryuk` lists nothing.
- **Languages:** the first ticket lists the epic's new folders in `WaitingForLanguages` (`LocalizationKeyTests`). The last one fills the nine `App.*.resx` files and takes that line out.
- **Pull requests:** one for each ticket, from a worktree of its own. Only the owner merges.
- **In the cloud** there's no `notes` folder and no copy of production. Download the epic's folder to `notes/epics/<epic>/` and Drive's "Cloud base" to `notes/cloud-base/`, both beside the checkout. Then run `bash ../notes/cloud-base/setup.sh ../notes/epics/<epic>/sample.sql` in the background. The database is called `ScoreTracker`. Run the tests with `LANG=en_US.UTF-8`. The machine can be wiped, so save the run log and the wrap-up to Drive after every step.
