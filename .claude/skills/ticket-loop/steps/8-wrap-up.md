# Phase 8 - Wrap up

**Runs** once the field test is done - the hand-off; the iteration is done. **Decides** nothing new:
the PR is left merge-ready, and the ticket gets its record and closes. **Nothing here waits on the
engineer:** each step below is done, not offered, and the message reports what was done.

- **Merge-ready.** Main merged in, the slow tiers green on the result, every finding settled, the
  description current. Never merge the PR or turn on auto-merge - the engineer merges. A PR that is
  already merged skips this.
- **Post the completion entry on the ticket:** one plain sentence on what shipped and whether people can
  use it yet - live, or waiting on the deploy - for a reader who hasn't followed it; then how to test,
  the requirement IDs that landed, the decisions with their provenance tags, the follow-ups, the launch
  notes as one list, and fixes to bugs that predate the ticket. Bugs the ticket introduced and fixed
  stay in the findings file.
- **Close the ticket once the PR merges** - when the engineer says it merged, or GitHub shows it. Until
  then the ticket waits; the session that hears it merged closes it.
- **Release:** a merge to `main` runs the pipeline, which waits for the engineer's approval before it
  deploys (`CLAUDE.md`, Commands).

## The message

The frame from SKILL.md, headed "Phase 8 of 8: Wrap up". Body: what was done - the PR's state (ready to
merge, or merged), the completion entry, and the ticket's status (closed, or waiting on the merge).

**What I need from you:** only what the loop can't do - the merge, the deploy's approval, and any launch
note to run. Otherwise, nothing.
