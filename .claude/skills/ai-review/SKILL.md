---
name: ai-review
description: Review a change the way the ticket loop's review does - a blind bug reviewer and a flag reviewer, then a skeptic that rules on every finding - and sort what it keeps into send back (the author fixes it, once, and no one else needs to see it) and escalate (it needs a person's eyes, sorted by how soon). Use it when someone says "review this change", "review my branch", "AI review PR 393" or "run the review on <branch>", or wants it run on a teammate's change before reading it. It runs locally and posts nothing unless asked.
---

# AI review

The ticket loop's review ([steps/6-execution.md](../ticket-loop/steps/6-execution.md), "Review - once"), run
on any change: this branch, another branch, or a pull request. The roles' briefs are the review's own, in
[ticket-loop/review/](../ticket-loop/review/): reviewer.md, flags.md and skeptic.md. Quality comes first: the review is sized for what it catches, not for what it spends.

## 1. Find the change

- **The change** is the diff from the branch it merges into (main unless you're told otherwise) to its head:
  `git fetch origin <target>`, the merge base, and `git diff <base>..<head>` written to a file in the scratchpad.
  For a pull request, read its source and target branches with
  `gh pr view <number> --json headRefName,baseRefName,title,body`.
- **The ticket** is the scope the change was built to, when it has one (`CLAUDE.md`, "Ticket skills", says where
  tickets live). Write its body and entries, the approved pre-review among them, to a scratchpad file. With no
  ticket, say so: the review runs on the change alone.
- **REVIEW.md** is the target branch's copy: `git show origin/<target>:REVIEW.md` to a scratchpad file, or
  note that the target has none.

## 2. The review: two blind sub-agents at once

The bug reviewer and the flag reviewer, each a general-purpose sub-agent that sees only what you hand it - never
this file, this conversation or another role's work:
- its one line: "you are a bug reviewer in a review: read <absolute path to review/reviewer.md> and do
  your part", or the same for the flag reviewer and flags.md;
- the diff file, and how to read the head: this worktree checked out on it, or `git show <head>:<path>`;
- the ticket file, and the REVIEW.md file or "none";
- where to write its reply, and to answer you in one line.

One bug reviewer, never two *(explicitly defined by engineer, 2026-11-07: a second is "just excessive")*.

## 3. The skeptic

- Write both lists into one findings file, each finding an entry with an id: the bug reviewer's regressions
  and bugs, and the flag reviewer's missed criteria, scope creep and flags.
- The skeptic (skeptic.md), handed the findings file and what the reviewers got, replies and rules on each
  entry in that file: each reply ends in its **Verdict:** line. It returns its list: per entry, the id, the
  verdict and one line, and for each Escalate its bucket and its three parts. Read each Decline's line.
- With no findings, it doesn't run.

## 4. The report

In the chat, in this order:
1. **Escalate - where a person should look.** The escalations under their buckets, in this order *(explicitly
   defined by engineer, 2026-11-13)*: **Fix or review before deploy**; **Not a blocker, still worth your
   eyes**; **Backlog, don't stress about it**. Each in three short parts, a few lines: What, Why, Suggested action, written as
   [review/writing.md](../ticket-loop/review/writing.md) says.
2. **Send back - for the author.** Each regression, bug and missed criterion to send back, with its fix, as
   one list the author works through once. No one else needs to see it.
3. The declined findings, counted in one line, and the flag reviewer's **Couldn't check** line.

Name the scratchpad folder that holds every role's file. Post on a pull request only when asked, and never a
security finding: the repo is public (`SECURITY.md`).

## Never

- Change, commit or push anything in the change under review.
- Show one role's work to another, except the findings file to the skeptic.
