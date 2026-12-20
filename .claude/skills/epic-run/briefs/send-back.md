# Send-back brief

Fill in the `<...>` parts, and send it to the PR's own builder by SendMessage, so it keeps its context. It is
the message a builder gets for its send backs: it applies already-ruled fixes to its PR, in its own worktree.
A fresh builder gets it only when the original is gone or out of context, with that builder's handoff notes:
start it with `isolation: "worktree"`, and its first step is `git checkout --detach <sha>`.

---

The review of your PR sent back fixes, already ruled: PR #<number> (<KEY>, "<title>"). Apply each exactly as
ruled, as commits on the PR's branch. <For a fresh builder: you take over this PR in PIU Scores, a .NET 10
solution, from the builder that built it. Read its handoff notes first: <paths>.>

The quota stop still binds: check `mcp__ccd_session_mgmt__get_usage` before each commit, start none within a
point of <95>%, and at it push what is complete and report.

## FIRST: your worktree
- **These fixes go in your own worktree,** where you built the PR, detached at <sha>, the PR's head.
- Run git commands plain, one per call. Never run commands in any other worktree.
- If its head isn't <sha>, or a command is refused, stop and report. Don't work around it.
- <If a lower PR's fixes must come in first, give the merge: `git merge --no-ff --no-commit <ref>`.
  Then the message file, then build before the fixes.>

## Read first
- **The findings:** `<run folder>\findings-<PR>.md`. Read each entry below - its **Reviewer:** or **Flag:** part,
  and its **Skeptic:** reply, which ends in the **Verdict:** line.
- **The specs** the fixes touch.

## The fixes
<One numbered item per fix: its entry's id, then the ruled fix exactly as the skeptic worded it, then the test
that proves it. Name the files and say what a test asserts.>

Keep each fix minimal. If a fix turns out not to work as described, or bigger than ruled, stop and report
rather than redesign it.

## How
- **Commits**, one per fix or as grouped above, each ending with a blank line and then
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`:
  - <the titles>
- **Build and tests.** Filter the output down to the failures.
  - after each commit, all green:
    - `dotnet build ScoreTracker/ScoreTracker.sln -c Debug`;
    - `dotnet test ScoreTracker/ScoreTracker.Tests/ScoreTracker.Tests.csproj`;
    - `dotnet test ScoreTracker/ScoreTracker.Tests.Api/ScoreTracker.Tests.Api.csproj`;
    - `dotnet test ScoreTracker/ScoreTracker.Tests.Components/ScoreTracker.Tests.Components.csproj`;
  - once at the end: <integration, when a fix touches SQL or a migration; E2E, when a fix touches a critical
    journey; otherwise "none, CI runs all five suites on the push">.
  - A new test should fail against the old code. Check it, and say so.
- **Push** as a fast-forward, with `git push origin HEAD:refs/heads/<branch>`.
  - Never force. If it's rejected because the branch moved, stop and report.
  - If the push itself is refused, create a local branch `bugfix/pr<number>` at your HEAD and report
    that instead.
- **Line endings.** Working-tree files are CRLF (LF in the index): keep them, and check `git diff`.
  Use the Edit or Write tools, and avoid `sed -i`.
- **Never** start Aspire or the AppHost, run Hangfire jobs, connect to any database other than
  Testcontainers, or run or edit exploration tests.

## Close it out
- **In the findings file,** add a line under each fixed entry: `**Outcome:** <what changed, the sha, the test>`.
  Don't touch the entries that aren't yours: <ids>.
- **On the PR,** update the description with `gh pr edit <number> --body-file <file>` when a fix changes what
  it says. Post no comments: the repo is public.

## Report back
- the commit shas and your new head, or the local branch if the push was refused;
- the test results per run;
- each entry's outcome;
- anything that went differently, including any public signature that changed, since a later PR may
  build on this branch.
