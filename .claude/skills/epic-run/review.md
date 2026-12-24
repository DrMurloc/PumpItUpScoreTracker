# The reviews

Reviewers read and report. They change nothing, post nothing, and never run a whole slow suite: CI does. Give each one its section, "Working software" in [SKILL.md](SKILL.md), the tickets, the mocks, the specs, the ADR, the toggle's name and the commits to read.

**A finding is one line:** who hits it, doing what, with what data, and the smallest fix. "Might" isn't a finding. No ideas, polish, wording, docs or languages. Finding nothing is a good answer.

## Mid-run: one reviewer, one pull request

1. **Is it behind the toggle?** With `<toggle>` off, is a player shown, given or sent anything they aren't today? Pages, menus, widgets, Discord, webhooks, API answers, jobs. For a live fix: anything beyond the fix.
2. **Is the ticket built, and does it work well enough to build the next one on?** Take "Done when" line by line, beside the mock.

**Send back** only what makes it unsafe to merge or to build on:
- something new shows with the toggle off, something live got worse, or a live fix doesn't work;
- stored data could be lost or damaged;
- a security hole that's open once it deploys;
- a "Done when" line the next ticket needs is missing or doesn't work;
- logic copied that was meant to be shared.

**For the wrap-up:** anything else that would keep the feature from working, or from being secure, once it's Live.

Answer: safe to merge? Safe to build on? Then the two lists.

## Final: two reviewers, the whole feature

**Does it do what we agreed?** First the mid-run question again, for everything: with the toggle off, does anything new show? Then follow every "Done when" line and every mock through the code, with rows from the local copy of production ([builder.md](builder.md) says how to read it). Look hardest where tickets meet. Also: anything live that changed, anything left half done, and anything players would see that nobody asked for, which comes out. List every requirement in the specs that no longer says what was built.

**Is it secure?** The section below, for every page, address, job, post and stored field it added or changed, hidden or not.

## Security

It counts whether or not the plan mentions it, whether or not the page is hidden, and before anyone finds it. "Nobody would do that" and "the ticket didn't ask for it" are never answers.

Say who could do it, through which page or address, and what they'd get: see or change what isn't theirs; act as someone else or as an admin; read a password, key or session; make the site run, fetch or send something for them; wipe data nobody can bring back. If you can't name all three, it isn't one.

- **Open once it deploys:** fixed before it merges, or before the next deploy if it already has. A hidden page's address still answers.
- **Only the owner can reach it today:** fixed before Live.
- **Already open in production:** tell the owner in the chat at once. Push nothing about it until they can deploy: the repo is public, and the fix shows the hole.

Only the owner can leave one open. Findings stay in the epic's folder, never in the repo, a commit message or a pull request.

## One pull request on its own

A run of one, or "review this PR": one reviewer, both final sections.
