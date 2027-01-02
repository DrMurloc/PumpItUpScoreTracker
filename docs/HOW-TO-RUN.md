# How to run it

## Set it up

1. Install [Git](https://git-scm.com/downloads), the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and
   [Docker Desktop](https://www.docker.com/products/docker-desktop/), and start Docker.
2. From the repo root, start the site:

   ```sh
   dotnet run --project ScoreTracker/ScoreTracker.AppHost
   ```

   It starts a SQL Server that keeps its data between runs, applies the migrations and opens a dashboard with the logs.
   The site is at `https://localhost:7144`.
3. On an empty database the site opens a setup page. Sign in with one press, paste the API token from your
   [Account page](https://piuscores.arroweclip.se/Account) on the live site, and press Populate. It reads the charts, the
   tier lists and your own scores through the public API, and changes nothing there.

Always start it through the AppHost. The web project on its own has no database, no migrations and no quick sign-in, and
isn't supported.

## Your own keys

Nothing needs one. A key switches on the feature it belongs to, and it goes in the AppHost's user-secrets:

```sh
dotnet user-secrets set "Google:ClientId" "..." --project ScoreTracker/ScoreTracker.AppHost
```

The AppHost passes on the sections named in `forwardedSections`, in
[AppHost.cs](../ScoreTracker/ScoreTracker.AppHost/AppHost.cs). Use accounts of your own: none are handed out.

- **`Discord:BotToken`:** never the live site's. A local run with it answers people as the real bot.
- **`PiuGame:ServiceUsername` and `PiuGame:ServicePassword`:** Phoenix 2's boards are behind a sign-in, and this account
  opens them. Use a throwaway one, never a player's.
- **`ClaudeApi:ApiKey`:** translates comments, and **every batch spends real money,** up to a monthly limit. Leave it out
  and comments still work, untranslated. It also settles what doesn't agree in a new patch on `/Admin/Charts`, one call
  an update. Without it, those songs wait for you.
- **`YouTube:ApiKey`:** finds the videos of a new patch on `/Admin/Charts`. Without it, only that button is off.
- **`StepFiles:GitHubToken`:** starts the work on an update's step charts from `/Admin/Charts`. Without it, only that
  button is off.
- **The database is not a key,** on purpose. A production address pasted here can't reach your local site.

## What works differently

- **Recurring jobs are parked.** `/hangfire` can start one by hand, but it opens only for the owner's account.
- **Webhooks only reach your own machine,** so a copy of real data can't post to a tool maker's server.
- **Photo uploads need [Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite),** and an uploaded
  photo still won't show, because its address is always the live site's.
- **A feature behind a toggle** is hidden until it's Live ([feature-toggles.md](specs/shell/feature-toggles.md)). To see
  one, set it Live and restart. When the row is already there, update it instead:

  ```sql
  INSERT INTO scores.FeatureToggle (Name, State, ChangedAt) VALUES ('Seasons', 'Live', SYSDATETIMEOFFSET())
  ```

## A second copy beside the live site

Two copies of the site can share one database, to try out a new server before players move to it. The new one gets
`Standby` = `true`. It answers pages and imports like the live one, and leaves alone what only one copy may do: recurring
jobs, the Discord bot, imports a restart cut short, and filling the recaps. Taking the setting out starts all of it.

- **`PreventRecurringJobs` can't do this.** The schedule is in the database both share, so it would park the live site's
  jobs too.
- **Both copies run the same version,** because they share the tables.
- **On Linux behind Azure,** the new one also needs `ASPNETCORE_FORWARDEDHEADERS_ENABLED` = `true`. Azure ends https in
  front of it, and without the setting the site takes itself for an http one, so signing in with Discord or Google fails.

## Poking at the database directly

While the AppHost runs: `localhost,14330`, user `sa`, password `LocalDev_Passw0rd!`.

- **Without the AppHost,** that port is closed, but the database is usually still up in Docker on a port of its own. Find
  it with `docker ps -a --filter volume=scoretracker-sql-data`, and `docker start` it if it's stopped. Never start a second
  SQL Server on that volume.
- **To swap in a new copy of real data,** import the `.bacpac` with SqlPackage as a database of its own, then rename the
  two. A copy taken from a running site can stop at Hangfire rows that point at nothing, with foreign keys left off: delete
  those rows, and check every foreign key back on.
- **With `sqlcmd`,** pass `-I`, or an insert into a table with a filtered index fails, and `-f 65001`, or anything but
  plain letters is garbled.
