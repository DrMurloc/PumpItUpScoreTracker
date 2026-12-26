# A run in the cloud

Scoping happens on the owner's computer. The run can happen in a cloud session, which has no `notes` folder and no copy of production. This page says what's different there. Everything else stays the same.

**It starts with the epic's name.** The epic's folder is in the owner's Google Drive, with the other tickets, and the Tickets sheet says what's built already. Download all of it to `notes/epics/<epic>/`, and the folder "Cloud base" beside it to `notes/cloud-base/`. `notes` sits beside the checkout, never inside it. If a file is missing or won't open, ask before the first builder starts.

**Drive keeps what the machine can't.** The machine can be wiped while nobody is using it. After every step, write `run-log.md` and `wrap-up.md` to the epic's folder in Drive and update the ticket's row in the sheet. Drive may refuse to change a file this session didn't make: then make the run's own copy there, and say so in its first line. When you come back, start from Drive and the pull requests, not from the disk.

**Set the machine up,** and again after a break, because programs don't survive one:

```sh
bash ../notes/cloud-base/setup.sh ../notes/epics/<epic>/sample.sql
```

It starts Docker, gets the right .NET SDK, makes the database, and loads the base rows with the epic's on top; name more files if tickets bring their own. The first time takes several minutes, so run it in the background. Its README, in the same folder, says who the made-up players are and how to sign in as one. Run the tests with `LANG=en_US.UTF-8`, or two calculator tests fail.

**Sample rows stand in for real data.** What they can't answer, nobody guesses: it's a line in `wrap-up.md`, under "To check on real data".

**GitHub:** the owner's "send it" is the yes to push each ticket's branch, `claude/<epic>-<ticket>`, and to open its draft pull request. `gh pr` is refused here, and the refusal says which `gh api` address does the same. Instead of `gh pr checks --watch`, subscribe to the pull request with `subscribe_pr_activity`, and read where its checks stand with `gh api repos/DrMurloc/PumpItUpScoreTracker/commits/<sha>/check-runs`.

**The weekly limit can't be read here.** A session that reaches it just stops, so leave that line out of the builder's brief and have every commit pushed.
