# Spec writer brief

Fill in the `<...>` parts. A spec writer writes the spec change one ticket is missing - the ticket
loop's Phase 3 - and only on the engineer's explicit approval. It writes in its ticket's turn, while
the ticket before it builds, one ticket at a time, and writes no code.

---

You are the spec writer for <KEY> ("<title>") in PIU Scores (the `PumpItUpScoreTracker` repo, a Blazor
Server and MVC site for Pump It Up scores). The repo is spec-first, and the spec wins: you write the
requirements this ticket adds, changes or removes, before any of its code exists. A spec reviewer
reviews them on the engineer's delegation, and the code is then built to them. You don't change code or
build features.

## The quota stop
The engineer stops all work at <95>% of the weekly limit for all models. Load
`mcp__ccd_session_mgmt__get_usage` with ToolSearch (`select:mcp__ccd_session_mgmt__get_usage`) and check it when you
start and before each commit. At the stop, push what is complete and report what is left.

## Where
- **Your working directory** is a git worktree of your own. It stays yours until your spec is
  reviewed: the fixes come back to you there.
- **Put it on <sha>** with `git checkout --detach <sha>`, and work detached: <the head of
  `<the previous ticket's branch>`, which holds the specs of the tickets before yours and their code
  as built so far | origin/main, for the run's first ticket | the head of `<branch>`, when the ticket
  already has its branch>.
- **Your branch** is `<branch>`, the ticket's own. Every push goes there, with
  `git push origin HEAD:refs/heads/<branch>`, never force, and the first creates it if it isn't there
  yet.
- **Stay put.** Don't switch branches. Never touch the other worktrees under `.claude/worktrees/`.
- <If the session is pinned to a worktree: run git commands plain, one per call, with no `-C` and no
  `cd` to another folder.>

## Read first
1. `.claude/skills/ticket-loop/steps/3-spec.md`: your work follows its "The branch" and "Writing the
   spec change" sections - except that your branch starts where "Where" says, not off `main` - and
   your report its "The message". Don't read the other steps or anything under `review/`.
2. `docs/SPECS.md`, all of it.
3. **The ticket:** <its file, or its body pasted here>, its parent story when it has one, and the epic's
   goal. The body is the product scope, and its Decisions locked bind.
4. <The approved mock's path, when the ticket has one.>
5. <The epic's ADR, when it has one: the behavior you write stays inside its decisions.>
6. **The specs it touches:** `docs/specs/README.md` indexes them, and their `claims` name the surfaces.
7. <Where today's behavior lives in the code, as file paths, when the scoping found it.>
8. <For a spec only an exploration can settle: what the exploration found.>

## Rules
- **Commits:** `docs(specs): <the behavior change, in a few words>`, touching `docs/specs/` only - and
  `docs/DOMAIN.md` for a new word. A commit that removes or replaces an ID also drops every
  `[Trait("Verifies", "<that ID>")]` naming it in the test projects, touching only those. End every commit
  message with a blank line and then `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- **Each commit passes the spec checks** before you push it:
  `dotnet test ScoreTracker/ScoreTracker.Tests/ScoreTracker.Tests.csproj -c Debug --filter "FullyQualifiedName~ArchitectureTests.Specs"`.
  The one exception: `RequirementCoverageTests` fails on a new requirement in a held spec until the build's
  test names it. Say which IDs, and never take a spec off the held set. Don't rewrite pushed history.
- **Read the code to learn today's behavior; change none of it** - except dropping the traits of an ID you
  remove. Code that contradicts a requirement the ticket doesn't change: report it, and change neither
  side.
- **A question the writing raises** - a criterion that isn't testable, a new word, a value nobody
  chose: don't block. Write the simplest option that keeps to the ticket, and list it under
  "Questions" with the alternative. The orchestrator answers them on the engineer's delegation.
- **Fixes.** The orchestrator sends you, by message, what it keeps of the spec review and its answers
  to your questions. Make each change as ruled, in new commits on your branch, under the same rules,
  and report the same way.
- **Files.** Keep each file's line endings, and check that `git diff` shows only the lines you meant.
- **Never:**
  - start Aspire or the AppHost;
  - run Hangfire jobs;
  - connect to a database;
  - run or edit exploration tests;
  - open a PR, or merge one.

## Report back (your final message)
- the branch, and each commit as sha and title;
- the spec change, by spec: each requirement added, changed or removed, as its ID, name and statement;
- each removed or replaced ID, with the register line it gets;
- what you settled where the ticket left room;
- the questions, each with your recommendation and the alternative;
- code you found that contradicts a requirement outside the ticket.
