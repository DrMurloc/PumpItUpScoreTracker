# Phase 3 - Spec

**Decides** what the system will do once the ticket ships: the requirements its specs gain, change or
lose, each with its scenarios. The repo is spec-first and the spec wins (`docs/SPECS.md`): the spec
change is written on the ticket's branch before any code, the engineer reviews it, and the code is
built to it. Approving it confirms every requirement in it. **Stays on** what someone outside the
code would notice - a page, an API answer, a job's schedule, a failure, an access rule. Nothing
here says how it gets built: no classes, layers, schema or tests.

**Runs** for every ticket that changes behavior a spec states, or adds behavior no spec describes yet.

## The branch

- **Cut the branch** off `main` - `claude/<slug>` - unless the ticket already has one. The spec
  commits go on it now and the code later, and one PR merges both, so `main` never describes unbuilt
  behavior. *(explicitly defined by engineer)*
- **A subtask's branch** carries only the requirements the subtask builds.
- **The commits:** `docs(specs): <the behavior change, in a few words>`, touching `docs/specs/` only -
  and `docs/DOMAIN.md` for a word the engineer chose. The one exception: a commit that removes or
  replaces an ID also drops every `[Trait("Verifies", "<that ID>")]` naming it in the test projects,
  touching only those. The old test no longer proves the new behavior, and the build tags its new
  tests with the new ID. Each commit passes `SpecRatchetTests`
  (`ScoreTracker.Tests/ArchitectureTests/Specs/`) and is pushed.
- **A new requirement waits for its test.** When the spec is in `RequirementCoverageTests`' held set,
  that check fails on the branch until the build's test names the new ID. Say so in the checkpoint, and
  never take the spec off the set (`docs/SPECS.md`, "Every requirement has a test").

## Writing the spec change

`docs/SPECS.md` says how specs are written here. The rules a change trips on:

- **Which spec:** the one whose front matter's `claims` lists the surface - the page, API endpoint,
  job, Discord post or event - even when the ticket calls the feature something else; otherwise the index,
  `docs/specs/README.md`, by the feature's name. Behavior no spec describes yet starts a new spec
  (`docs/SPECS.md`).
- **Every acceptance criterion that changes behavior lands as at least one requirement,** and every
  requirement has a scenario. A criterion that can't be written as Given/When/Then isn't testable
  yet: make it a question.
- **Rules at the level people talk about the feature,** not the level the code branches at: rules
  that would always change together are one rule, with a table for their cases.
- **Fields are requirements:** a change that adds or renames fields lists each one - its name, what
  it holds, its values or where they come from. An approved mock's field list carries over as written.
- **IDs:** a new requirement takes the spec's next free number. A reworded one, or one whose values
  or scenarios change, keeps its ID; one whose subject, trigger or outcome changes takes a new ID, and
  the old one is removed as replaced. A removed one is deleted from the spec and recorded in the
  index's Removed register; its number never returns. Once merged, an ID is never reused or
  renumbered: two branches can take the same new number, so re-check the highest ID each time main
  is merged in - the branch that merges second takes the next free one.
- **Claims move with the surfaces:** a new page, API endpoint, job, Discord post or event joins the
  front matter's `claims`; a removed one leaves it.
- **Behind a setting:** a requirement whose behavior a setting switches opens with a Where clause, in
  the name the other specs give that setting - *Where recurring jobs are parked
  (`PreventRecurringJobs`)* - and never says whether it is on anywhere.
- **A Bug** usually meets a spec that already says the right thing: the change adds the scenario that
  would have caught it. When the spec was wrong too, it corrects the requirement.
- **Words:** every term a requirement uses is already in use - in `docs/DOMAIN.md`, the vertical's own
  model, the ticket, or on a surface people use. A coined or business-specific word is a question, with
  where it came from; a chosen one enters `docs/DOMAIN.md` with this phase's commits. Industry terms
  pass.
- **No Status lines, Out lines, ticket keys or provenance tags:** the engineer's approval confirms
  the spec, and the ticket keeps the history.
- **The spec wins outside the ticket too:** where today's code contradicts a requirement this ticket
  doesn't change, report it under For later - never re-spec it or fix it here.

## The message

The frame from SKILL.md, headed "Phase 3 of 8: Spec". Body:

1. **The branch** - its name, its spec commits, and a link to its diff against `main`.
2. **The spec change**, by spec - each requirement added, changed or removed: its ID, name and
   statement, with its decision table where it has one. The scenarios are in the branch's diff.
3. **Removed or replaced** - each ID and the register line it gets.
4. **Settled in the writing** - each value or detail the ticket left open that the writing had to
   pick (a limit, a time window, what a person is told), so the review sees it.
5. **For later** - contradictions in today's code outside this ticket, and anything else that needs
   nothing from the reader.

**What I need from you:** the review - approving the spec confirms every requirement in it, and the
code will be held to it; each question the writing raised (a criterion that isn't testable, a new
word, a value nobody chose), with a recommendation.

## Moving on

When you think the spec change is reviewed - no question open - the checkpoint asks one question:
"Post the spec on the ticket and move on to <next phase>?" The entry is headed **Spec - reviewed by
<engineer> on <date>**: the branch, and the requirement IDs added, changed or removed, by spec. On the
yes, the ticket moves to **Ready for Work** - its branch open, its spec change committed and reviewed
*(explicitly defined by engineer)*; one already past that status stays where it is.
