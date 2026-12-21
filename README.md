# PumpItUpScoreTracker

The code behind [PIU Scores](https://piuscores.arroweclip.se/), a community-run site for tracking Pump It Up scores,
leaderboards, tournaments and progress.

## Run it

Install Git, the .NET 10 SDK and Docker Desktop, then:

```sh
git clone https://github.com/DrMurloc/PumpItUpScoreTracker.git
cd PumpItUpScoreTracker
dotnet run --project ScoreTracker/ScoreTracker.AppHost
```

It starts its own database and the site, at `https://localhost:7144`. A setup page there fills it with real charts and
your own scores, using a free token from your PIU Scores account. More in [HOW-TO-RUN.md](docs/HOW-TO-RUN.md).

## Find your way

- [docs/specs/](docs/specs/) says what each feature does, one file each.
- [ARCHITECTURE.md](docs/ARCHITECTURE.md) says how the code is shaped, and why.
- [DOMAIN.md](docs/DOMAIN.md) explains the game's words.
- Building a tool? Start at [Developers](https://piuscores.arroweclip.se/Developers).
  [Swagger](https://piuscores.arroweclip.se/swagger) has every endpoint.

## Help out

Read [CONTRIBUTING.md](docs/CONTRIBUTING.md) first. Changes are talked through on
[Discord](https://discord.gg/AvS5PxnvSN). Report a security problem privately, as [SECURITY.md](SECURITY.md) says.

[MIT](LICENSE) &copy; 2022 DrMurloc
