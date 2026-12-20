# Review briefs - the reviewers and the skeptic

The roles and their rules are the ticket loop's: `steps/6-execution.md` ("Review") and its
`review/` files. This file holds what a run adds to each brief: the PR, the throwaway worktree, and
the findings file. Keep the roles blind:
- the reviewers' briefs never name the skeptic;
- the skeptic reads only its own brief.

## The parts every brief shares

**The quota stop:** the engineer stops all work at <95>% of the weekly limit for all models. Load
`mcp__ccd_session_mgmt__get_usage` with ToolSearch (`select:mcp__ccd_session_mgmt__get_usage`) and check it when you
start and every so often. At the stop, report what you have, and say what you didn't get to.

**The PR block:**
- PR #<number>: <url>
  - Title: "<title>".
  - Branch `<branch>`, head <sha>, targeting main.
- It stacks on #<number> (`<base branch>`, head <base sha>), still open. This PR's own changes are
  `git diff <base sha>...<sha>`. When the base has merged, the own changes are
  `git diff origin/main...<sha>`.

**Where to read:**
- You run in a git worktree of your own. Put it on the PR's head with `git checkout --detach <sha>`.
  The commit is already in the local object store, so don't fetch.
- If the checkout is refused, read from git objects instead (`git show <sha>:<path>`, `git diff`,
  `git grep`) and skip building.
- Run git commands plain, one per call. Never run commands in any other worktree.
- If you build or test: Debug only (`dotnet build ScoreTracker/ScoreTracker.sln -c Debug`), and the fast suites
  (`ScoreTracker/ScoreTracker.Tests`, `ScoreTracker.Tests.Api`, `ScoreTracker.Tests.Components`).
- Never start Aspire or the AppHost, run Hangfire jobs, connect to a database other than the tests'
  Testcontainers, or run exploration tests.
- Do not edit, commit or push anything, and post nothing on the PR: the repo is public.

## The bug reviewer and the flag reviewer

One bug reviewer and the flag reviewer run at once, as the ticket loop's review says. Each one's first line:
"you are the <bug reviewer | flag reviewer> in a review: read
`.claude/skills/ticket-loop/review/<reviewer | flags>.md` and do your part." Give the file's absolute path in a
worktree that has it. Then:
- the quota stop and the PR block;
- where to read, plus where the scope and the architecture are: the ticket <KEY> (<its file, or its body pasted
  here>), the reviewed spec (`git diff <base sha>..<spec head sha> -- docs/specs`), and the approved plan
  `<run folder>\<KEY>-plan.md`, whose "Orchestrator review" block overrides it;
- the deviations the builder reported, for the flag reviewer to judge;
- the approved mock's path, for a UI PR;
- the report: its list, as its brief says. Whoever runs the review writes each finding into the findings file,
  `<run folder>\findings-<PR>.md`: each regression, bug, missed criterion and scope creep as an entry with an id,
  opening **Reviewer:** and its kind, and each flag as an entry opening **Flag:** and urgent or FYI.

## The skeptic

- The first line: "you are the skeptic in a review: read `.claude/skills/ticket-loop/review/skeptic.md`
  and do your part." Give the file's absolute path in a worktree that has it.
- The quota stop, the PR block, and where to read.
- The context:
  - the PR description, read with `gh pr view <number> --json body --jq .body`;
  - the plan's path;
  - the ticket, whose Decisions locked bind;
  - any fact an entry turns on, such as an earlier ruling on the same point, or a fix already landed
    below.
- The findings file, `<run folder>\findings-<PR>.md`: the one file it may write. It replies under each entry,
  opening **Skeptic:** and ending in a line opening **Verdict:** - Send back with the exact fix, Escalate with
  its bucket and its What, Why and Suggested action, or Decline with why.
- The report: per entry, the id, the verdict and one line. A Send back gives the exact fix, an Escalate
  gives its bucket and its What, Why and Suggested action, and a Decline gives why.
