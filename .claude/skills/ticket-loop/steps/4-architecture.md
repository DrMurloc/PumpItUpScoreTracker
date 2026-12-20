# Phase 4 - Architecture: the engineer's pre-review

**Decides** how the approved scope gets built: which classes, where they live, how they connect, and
the words they are named in. **The bar:** the architecture fits the codebase and each name says what
its class does, so nobody needs to read every line to trust it. **Leaves out** a product recap and a
behavior recap - the approved scope, the mocks and the reviewed spec hold them.

It is the engineer's pre-review, not an architect's. The header line says so: "This is your
architectural pre-review: approve it if the structure and the names make sense to you. The
architecture docs are there if you want to check anything, and we can always iterate."

## Research - trace before you write

- **The rules:** `docs/ARCHITECTURE.md` (the verticals, the layers, how they may talk) and
  `CLAUDE.md`'s Architecture conventions (the layer graph, each project's allowed packages, messages,
  ports, cache keys, the one DbContext), plus `docs/UX-GUIDELINES.md` or `docs/HOW-TO-TEST.md` when the
  change touches their axis.
- **The effort's ADR:** when the ticket's epic or refactor has one, it is that effort's architectural
  decision - how it reads `docs/ARCHITECTURE.md` - so design inside it; a design that departs from it is
  a question. It is not governance: cite `docs/ARCHITECTURE.md`, never an ADR, as the codebase's rules.
- **The behavior this design has to deliver:** the reviewed spec change on the ticket's branch - the
  contract the code is held to - with the approved scope and mocks, and the specs in `docs/specs/`
  that claim the other surfaces it touches.
- **The code:** trace every flow the change touches, end to end, in the vertical's own pattern - where
  its rules actually run - rather than an assumed one. Grep the real blast radius; never trust a
  list. An Explore sub-agent can find where things are, but every file the plan changes, you open
  yourself: a file you have not opened cannot be in the plan.
- **The ticket's own technical scope** - an entry from product scoping - is a hint, not a plan: main
  has moved since, and product scoping doesn't dig as deep as this phase. Read it, then work from
  main. Where you land somewhere else, say so in one line; that line is how a constraint the ticket
  didn't flag gets caught. **Exception:** a detail the ticket marks as important - often for a reason
  that isn't obvious - binds like Decisions locked. List those under "Held from the ticket"; one that
  looks wrong becomes a question, never a workaround.
- **A design finding that would change what the approved scope promises,** or a requirement a spec
  states, is a feature question: ask it. An answer that changes a requirement amends the spec on the
  branch first, in a commit of its own.

## The message

The frame from SKILL.md, headed "Phase 4 of 8: Architecture". Tables over prose: name each class once,
in its table, and refer to it after that. A typical ticket's pre-review fits in about 1,000 words; a
big one runs longer through its tables, not its prose. Body sections in this order - Verticals, Data
and Pattern breaks say "none" when empty, because that tells the reader something; skip any other
empty section.

1. **Summary** - the body's opening two or three sentences: which verticals and projects change, what
   is new, and what is not (no new project, event or external write, when that holds).
2. **Verticals** - the verticals that change, and the ones only read, each with the contract or
   published port it goes through (existing or new). The one rule: never another vertical's tables or
   internals.
3. **The classes, by layer** - a table per changed vertical (Contracts / Domain / Application /
   Infrastructure / Wiring) and one for each shared project touched (SharedKernel, Domain, Application,
   Data, Web, CompositionRoot). Each new, changed or deleted type appears once, with a one-line job;
   for a changed type, what changes. Name new types in the ubiquitous language - words the language
   gate (below) lets through - so the name says what it does without the code; a class name is no
   place to coin a word. A layer with nothing gets one line saying why.
4. **How it flows** - the actions that cross layers, one line each, by the class names above. For
   example: Save in `RecordScoreForm` -> `UpdatePhoenixBestAttemptCommand` (ScoreLedger's Contracts) ->
   its handler (Application) -> the record repository (Infrastructure) -> the form shows the saved
   score. An action that shares an earlier path says so and gives only what differs.
5. **Rules and tests** - one table: each acceptance criterion, with the requirements the reviewed
   spec adds or changes for it (by ID), then each invariant or guard neither names; the class that
   enforces it; and the test that proves it (tier and test class; tiers below). Then one line for the
   tests no rule owns - the ratchets, the browser journeys.
6. **Data** - tables, columns (type, null, default) and indexes; the owning vertical; the migrations
   (`CLAUDE.md`, "One DbContext"). A table is archived, never dropped.
7. **Pattern breaks** - anything that bends `docs/ARCHITECTURE.md` or `CLAUDE.md`'s conventions: a new
   project, a new package, a reference outside the layer graph, a read of another vertical that skips
   its contract, a new event, a write to an external system, a second DbContext or scheduler. A
   strategic one - a new vertical or cross-vertical dependency, a change in technology, a new or changed
   codebase-wide pattern, a shared contract the whole codebase builds on, or a change to the dependency
   rules - gets talked through now and lands as an ADR (`docs/adr/`), an amendment to the ADR of the
   ticket's epic or refactor when it has one: make it a question. The ADR starts from
   `docs/ARCHITECTURE.md`, names in its Related line the sections it interprets or extends, and records
   that decision only; behavior stays in the spec, and class shapes, ports and names stay in the
   ticket. A change the break would make to `docs/ARCHITECTURE.md` is a question of its own (SKILL.md,
   "Decision rules"). That doc holds rules, not maps: where things are is `docs/CODE-MAP.md`.
8. **Held from the ticket** - the flagged details you are treating as binding.
9. **Technical calls I'm taking** - "taking X unless you say otherwise".
10. **Check early** - each technical unknown (a framework behavior, a third-party fact) and how it
    gets proven before the code that depends on it.
11. **New words** - the gate (below): each term the design introduces, where it came from, and what
    it would replace. "None" is worth saying.

**What I need from you:** each new word, to approve or rename; each change to `docs/ARCHITECTURE.md`,
by itself; and the feature questions this phase surfaced - table names, API routes and fields, config
keys and Discord command names count, because people and other systems depend on them.

## Language ubiquity: the gate

The architecture is where the ubiquitous language is held, and so where most of DDD is enforced: a
word that names a class becomes a column, an API field, a label and a spec's term. **Every term a name
or a requirement uses must already be in use** - in `docs/DOMAIN.md`, in a spec, in the vertical's own
model, in the ticket (its acceptance criteria, Decisions locked, the engineer's words in the session),
or on a surface people already use. **A word the AI coined does not pass.**

- **Each new term is a question,** listed at the checkpoint with where it came from. It enters
  `docs/DOMAIN.md` with the first commit that uses it, and the pre-review's entry tags it
  *explicitly defined by engineer* or *suggested by AI, accepted by engineer*; a word is never
  *implicitly accepted* or *decided by AI mid-loop*. Until then, say it in words already in use.
- **One concept, one name.** A synonym for a term already in use is a new word too, and the existing
  term wins.
- **Inside one vertical, a word means one thing.** Two verticals may use the same word differently -
  that is what a bounded context allows - so a term that crosses a boundary names its vertical.
- **Words a person reads on screen are copy,** through `L[...]` in every locale (`CLAUDE.md`, UI
  conventions), never the model's names.
- **Industry terms pass;** only a coined or business-specific word is a question.

## Test tiers - `docs/HOW-TO-TEST.md`

Derive the tests from the behavior - the acceptance criteria and the scenarios of the requirements
the reviewed spec adds or changes - not from the implementation: each scenario is at least one test,
and a test that proves a requirement names it with `[Trait("Verifies", "<ID>")]` (`docs/SPECS.md`,
"Tests name what they verify"). Take the lowest tier that can catch the defect:
- A value type, a domain service, a pure rule: **unit** in `ScoreTracker.Tests/DomainTests/` - real
  objects, nothing mocked.
- A handler or a saga: **component** in `ScoreTracker.Tests/ApplicationTests/`, its ports mocked with
  Moq.
- What a page or component renders and how it reacts (markup, parameters, events): **bUnit** in
  `ScoreTracker.Tests.Components` - in-process, no browser, no Docker.
- The shape of a public API answer: `ScoreTracker.Tests.Api`. A golden diff is breaking-change review.
- A repository, a DB constraint, a migration, or real SQL behavior: **integration** in
  `ScoreTracker.Tests.Integration` on a real SQL Server in Testcontainers - needs Docker. SQL Server is
  never replaced with an in-memory provider, so a unit test cannot prove any of these.
- A critical whole-workflow journey: **E2E** in `ScoreTracker.Tests.E2E`, Playwright against the real
  app - needs Docker. Nothing a lower tier can catch goes here.
- A third-party system (the official PIU site, Discord): never faked as a whole - mock its port above
  the adapter, and stub HTTP at the boundary where the tier needs it.
- A third-party fact you cannot confirm from code: an exploration-test candidate - a question, never
  created without a yes (SKILL.md, "Decision rules").
- A rule the architecture tests hold (`ScoreTracker.Tests/ArchitectureTests/`): the change keeps them
  green, and a new one lands with zero violations.

## An Epic: its ADR

An Epic isn't built itself, so its pre-review is its ADR - the effort's architectural decision
(`docs/adr/`) - not a class list, which each story's pre-review decides.
- **Start from `docs/ARCHITECTURE.md`,** which answers most of the ADR's questions: point at what it
  already answers rather than deciding it again, and name in the ADR's Related line the sections it
  interprets or extends.
- **The ADR records how this effort reads it,** a new technology included, and only that: behavior
  stays in the epic and its specs.
- **A change the effort would need in `docs/ARCHITECTURE.md`** is a question of its own (SKILL.md,
  "Decision rules").

The checkpoint's body is the ADR's text, then its pattern breaks and new words. When it is done, the
move is "Commit the ADR, open its PR and point the epic at it?" - an Epic runs no later phase.

## Moving on

When you think the pre-review is done - no question open - the checkpoint asks one question: "Post
the pre-review on the ticket and move on to <next phase>?" The entry is headed **Technical scope -
architectural pre-review, approved by <engineer> on <date>**, provenance tags and the approved new
words included; skip the post for a tiny ticket when the engineer says so. The status stays where it
is.
