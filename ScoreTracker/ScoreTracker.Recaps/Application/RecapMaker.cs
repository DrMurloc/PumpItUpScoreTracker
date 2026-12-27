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
        var parts = known.All.Where(player => player.Value.Part != null && !read.Scores.ContainsKey(player.Key))
            .ToDictionary(player => player.Key, player => player.Value.Part!);
        foreach (var (player, scores) in read.Scores) parts[player] = TheirPart.Of(scores, null);
        foreach (var player in read.Players)
            if (PartOf(player, charts) is { } part) parts[player.Id] = part;
            else parts.Remove(player.Id);

        IReadOnlyDictionary<Guid, Recap> recaps = new Dictionary<Guid, Recap>();
        var everybody = PutTogether(read.There, charts, parts, known, now);
        if (everybody != null) (everybody, recaps) = RecapsOf(read.Players.Where(player => parts.ContainsKey(player.Id)), everybody);

        var areOfThisMaking = everybody != null && known.AreNearlyAll(player => parts.ContainsKey(player)
            && (read.Scores.ContainsKey(player) || known.HasAPartOfThisMaking(player)));
        var leftOut = known.All.Where(player => player.Value.Part != null && !parts.ContainsKey(player.Key)).Select(player => player.Key).ToArray();
        if (everybody == null) known.LeaveOutUntilTheNextStart(leftOut);
        return (read.Scores.Keys.Union(everybody == null ? [] : leftOut).Select(player => parts.TryGetValue(player, out var part)
            ? new WorkedOut(player, part, recaps.GetValueOrDefault(player), areOfThisMaking || part.Year == null)
            : new WorkedOut(player, null, null, true)).ToArray(), everybody?.InEveryDeck());
    }

    public TheirPart? PartOf(RecapPlayer player, ChartsOfTheYear charts)
    {
        return Try("Working out the recap of", player.Id, () => TheirPart.Of(player.Scores,
            YearForOthers.Of(new TheirYear(new PlayersYear(player, new Crowd(charts, []))))));
    }

    public (Everybody Everybody, IReadOnlyDictionary<Guid, Recap> Recaps) RecapsOf(IEnumerable<RecapPlayer> players, Everybody everybody)
    {
        var years = players.Select(player => Try("Working out the recap of", player.Id, () => WorkOut(player, everybody)))
            .OfType<WhatCameOut>().ToArray();
        var summaries = everybody.Recaps.ToDictionary();
        foreach (var year in years) summaries[year.Player.Id] = year.Summary;
        everybody = everybody with { Recaps = summaries };
        return (everybody, years.Select(year => Try("Writing the recap of", year.Player.Id, () => RecapWriter.Write(year.Year, year.Who,
            year.Achievements, year.Summary, new Others(everybody, year.Year.Year)))).OfType<Recap>().ToDictionary(recap => recap.UserId));
    }

    private Everybody? PutTogether(WhatThereWas there, ChartsOfTheYear charts, Dictionary<Guid, TheirPart> parts, KnownPlayers known,
        DateTimeOffset now)
    {
        var summaries = known.All.Where(player => player.Value.Summary != null)
            .ToDictionary(player => player.Key, player => player.Value.Summary!);
        while (known.AreNearlyAll(parts.ContainsKey))
            try
            {
                return Of(parts);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                var odd = parts.Where(part => Try("Comparing anybody with", part.Key,
                    () => Of(new Dictionary<Guid, TheirPart> { [part.Key] = part.Value })) == null).Select(part => part.Key).ToArray();
                if (odd.Length == 0) throw;

                foreach (var player in odd) parts.Remove(player);
            }

        return null;

        Everybody Of(IReadOnlyDictionary<Guid, TheirPart> some)
        {
            var years = some.Values.Select(part => part.Year).OfType<YearForOthers>().ToArray();
            var everybody = new Everybody(there, charts, some, SecondAccounts.Among(years, charts.All), now) { Recaps = summaries };
            everybody.PutTogether();
            return everybody;
        }
    }

    private static WhatCameOut WorkOut(RecapPlayer player, Everybody everybody)
    {
        var year = new PlayersYear(player with { SecondAccountOf = everybody.FirstAccountOf(player.Id) }, everybody.Crowd);
        var theirs = new TheirYear(year);
        var achievements = Achievements.Of(year, new Others(everybody, year));
        var who = WhoTheyAre.Of(theirs, everybody.Recaps.GetValueOrDefault(player.Id));
        return new WhatCameOut(theirs, who, achievements, RecapWriter.Summary(year, who, achievements));
    }

    private T? Try<T>(string what, Guid userId, Func<T> workOut) where T : class
    {
        try
        {
            return workOut();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            logger.LogError(ex, "{What} {UserId} failed", what, userId);
            return null;
        }
    }

    private sealed record WhatCameOut(TheirYear Year, WhoTheyAre Who, IReadOnlyDictionary<Achievement2026, Deed> Achievements,
        RecapSummary Summary)
    {
        public RecapPlayer Player => Year.Year.Player;
    }
}
