using Microsoft.Extensions.Logging;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;

namespace ScoreTracker.Recaps.Application;

internal sealed class RecapMaker(ILogger<RecapMaker> logger)
{
    public (IReadOnlyList<WorkedOut> WorkedOut, RecapShared? Shared) Make(PlayersRead read, KnownPlayers known, DateTimeOffset now)
    {
        var charts = new ChartsOfTheYear(read.There);
        var made = read.Scores.ToDictionary(player => player.Key, player => (TheirPart?)TheirPart.Of(player.Value, null));
        foreach (var player in read.Players) made[player.Id] = PartOf(player, charts);

        var parts = known.All.Where(player => player.Value.Part != null)
            .ToDictionary(player => player.Key, player => player.Value.Part!);
        foreach (var (player, part) in made)
            if (part == null) parts.Remove(player);
            else parts[player] = part;
        if (!known.AreNearlyAll(parts.ContainsKey))
            return (made.Select(player => new WorkedOut(player.Key, player.Value, null, player.Value?.Year == null)).ToArray(), null);

        var years = parts.Values.Select(part => part.Year).OfType<YearForOthers>().ToArray();
        var (everybody, recaps) = RecapsOf(read.Players.Where(player => made[player.Id] != null),
            new Everybody(read.There, charts, parts, SecondAccounts.Among(years, charts.All), now)
            {
                Recaps = known.All.Where(player => player.Value.Summary != null)
                    .ToDictionary(player => player.Key, player => player.Value.Summary!)
            });
        var isComparedWithThisMaking = known.AreNearlyAll(player => made.TryGetValue(player, out var part)
            ? part != null
            : known.HasAPartOfThisMaking(player));
        return (made.Select(player => new WorkedOut(player.Key, player.Value, recaps.GetValueOrDefault(player.Key),
            isComparedWithThisMaking || player.Value?.Year == null)).ToArray(), everybody.InEveryDeck());
    }

    public TheirPart? PartOf(RecapPlayer player, ChartsOfTheYear charts)
    {
        return Try(player, () => TheirPart.Of(player.Scores,
            YearForOthers.Of(new TheirYear(new PlayersYear(player, new Crowd(charts, []))))));
    }

    public (Everybody Everybody, IReadOnlyDictionary<Guid, Recap> Recaps) RecapsOf(IEnumerable<RecapPlayer> players, Everybody everybody)
    {
        var years = players.Select(player => Try(player, () => WorkOut(player, everybody))).OfType<WhatCameOut>().ToArray();
        var summaries = everybody.Recaps.ToDictionary();
        foreach (var year in years) summaries[year.Player.Id] = year.Summary;
        everybody = everybody with { Recaps = summaries };
        return (everybody, years.Select(year => Try(year.Player, () => RecapWriter.Write(year.Year, year.Who, year.Achievements,
            year.Summary, new Others(everybody, year.Year.Year)))).OfType<Recap>().ToDictionary(recap => recap.UserId));
    }

    private static WhatCameOut WorkOut(RecapPlayer player, Everybody everybody)
    {
        var year = new PlayersYear(player with { SecondAccountOf = everybody.FirstAccountOf(player.Id) }, everybody.Crowd);
        var theirs = new TheirYear(year);
        var achievements = Achievements.Of(year, new Others(everybody, year));
        var who = WhoTheyAre.Of(theirs, everybody.Recaps.GetValueOrDefault(player.Id));
        return new WhatCameOut(theirs, who, achievements, RecapWriter.Summary(year, who, achievements));
    }

    private T? Try<T>(RecapPlayer player, Func<T> workOut) where T : class
    {
        try
        {
            return workOut();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Working out the recap of {UserId} failed", player.Id);
            return null;
        }
    }

    private sealed record WhatCameOut(TheirYear Year, WhoTheyAre Who, IReadOnlyDictionary<Achievement2026, Deed> Achievements,
        RecapSummary Summary)
    {
        public RecapPlayer Player => Year.Year.Player;
    }
}
