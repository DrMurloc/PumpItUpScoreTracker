# A run in the cloud

Scoping happens on the owner's computer. The run can happen in a cloud session, which has no `notes` folder and no copy of production. This page says what's different there. Everything else stays the same.

**It starts with the epic's name.** The epic's folder is in the owner's Google Drive, with the other tickets, and the Tickets sheet says what's built already. Download all of it to `notes/epics/<epic>/`, beside the checkout, never inside it. If a file is missing or won't open, ask before the first builder starts.

**Drive keeps what the machine can't.** The machine can be wiped while nobody is using it. After every step, write `run-log.md` and `wrap-up.md` to the epic's folder in Drive and update the ticket's row in the sheet. Drive may refuse to change a file this session didn't make: then make the run's own copy there, and say so in its first line. When you come back, start from Drive and the pull requests, not from the disk.

**Set the machine up,** and again after a break, because programs don't survive one:

1. Start Docker: `dockerd > /tmp/dockerd.log 2>&1 &`
2. Start the AppHost once, yourself, until the site answers. It makes the database and applies the migrations. Then stop it: the database stays up.
3. Load the epic's sample rows, once per database, with the password from the AppHost's `appsettings.json`:

   ```sh
   docker exec -i <container> /opt/mssql-tools18/bin/sqlcmd -C -I -b -f 65001 -S localhost -U sa -P '<password>' -d ScoreTracker < sample.sql
   ```

**Sample rows stand in for real data.** What they can't answer, nobody guesses: it's a line in `wrap-up.md`, under "To check on real data".

**GitHub:** the owner's "send it" is the yes to push each ticket's branch, `claude/<epic>-<ticket>`, and to open its draft pull request. `gh pr` is refused here, and the refusal says which `gh api` address does the same. Instead of `gh pr checks --watch`, subscribe to the pull request with `subscribe_pr_activity`, and read where its checks stand with `gh api repos/DrMurloc/PumpItUpScoreTracker/commits/<sha>/check-runs`.

**The weekly limit can't be read here.** A session that reaches it just stops, so leave that line out of the builder's brief and have every commit pushed.
