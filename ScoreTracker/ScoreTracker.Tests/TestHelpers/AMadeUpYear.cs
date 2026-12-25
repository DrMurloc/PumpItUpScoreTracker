using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;

namespace ScoreTracker.Tests.TestHelpers;

internal static class AMadeUpYear
{
    public static readonly DateTimeOffset AMondayEvening = new(2026, 9, 21, 19, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset InDecember = new(2026, 12, 14, 11, 45, 0, TimeSpan.Zero);

    public static MeasuredBadge? Measured(this Badge2026 badge, RecapPlayer player, params RecapPlayer[] others)
    {
        return badge.Measured(player, new EverybodyBuilder().With(others));
    }

    public static MeasuredBadge? Measured(this Badge2026 badge, RecapPlayer player, EverybodyBuilder everybody)
    {
        var crowd = new Crowd(everybody.With(player).Build());
        return Badges.Of(player, crowd).TryGetValue(badge, out var measured) ? measured : null;
    }

    public static bool IsHeldBy(this Badge2026 badge, RecapPlayer player, params RecapPlayer[] others)
    {
        return badge.Measured(player, others) is { IsEarned: true };
    }

    public static Deed? DoneBy(this Achievement2026 achievement, RecapPlayer player, params RecapPlayer[] others)
    {
        return achievement.DoneBy(player, new EverybodyBuilder().With(others));
    }

    public static Deed? DoneBy(this Achievement2026 achievement, RecapPlayer player, EverybodyBuilder everybody,
        DateTimeOffset? now = null)
    {
        return AchievementsOf(player, everybody, now).GetValueOrDefault(achievement);
    }

    public static IReadOnlyDictionary<Achievement2026, Deed> AchievementsOf(RecapPlayer player,
        EverybodyBuilder? everybody = null, DateTimeOffset? now = null)
    {
        var all = (everybody ?? new EverybodyBuilder()).With(player).Build();
        var crowd = new Crowd(all);
        var badges = all.Players.ToDictionary(other => other.Id, other => Badges.Of(other, crowd));
        return Achievements.Of(player, badges[player.Id], new Others(all, crowd, badges, now ?? InDecember));
    }

    public static (RecapShared Shared, IReadOnlyDictionary<Guid, Recap> Recaps) WorkedOut(this EverybodyBuilder everybody,
        IReadOnlyDictionary<Guid, RecapSummary>? before = null)
    {
        var (morning, recaps) = new RecapMaker(NullLogger<RecapMaker>.Instance).Make(everybody.Build(),
            before ?? new Dictionary<Guid, RecapSummary>(), InDecember);
        return (morning.InEveryDeck(), recaps.ToDictionary(recap => recap.UserId));
    }

    public static RecapDeck DeckAfterTheMorningOf(this RecapPlayer player, EverybodyBuilder everybody)
    {
        var maker = new RecapMaker(NullLogger<RecapMaker>.Instance);
        var (morning, _) = maker.Make(everybody.Build(), new Dictionary<Guid, RecapSummary>(), InDecember);
        return maker.MakeOne(player, null, morning)!.Deck;
    }

    public static RecapDeck DeckOf(RecapPlayer player, params RecapPlayer[] others)
    {
        return new EverybodyBuilder().With(others).With(player).WorkedOut().Recaps[player.Id].Deck;
    }

    public static PlayersYear Holding(this RecapPlayer player, Crowd crowd, params (Badge2026 Badge, double Value)[] badges)
    {
        return new PlayersYear(player, crowd,
            badges.ToDictionary(badge => badge.Badge, badge => new MeasuredBadge(badge.Value, true)));
    }

    public static Chart[] Charts(int count, int level, ChartType type = ChartType.Single, string song = "Song")
    {
        return Enumerable.Range(1, count).Select(i => new ChartBuilder().WithSongName($"{song} {type}{level} {i}")
            .WithType(type).WithLevel(level).WithNoteCount(1000).Build()).ToArray();
    }

    public static RecapPlayBuilder[] Plays(int count, Func<int, Chart> chart)
    {
        return Enumerable.Range(0, count).Select(i => new RecapPlayBuilder().On(chart(i))).ToArray();
    }

    public static RecapPlay[] InSessionsOf(this IEnumerable<RecapPlayBuilder> plays, int songs,
        DateTimeOffset? from = null, int daysApart = 1)
    {
        return plays.Select((play, i) => play.At((from ?? AMondayEvening).AddDays(i / songs * daysApart)
            .AddMinutes(4 * (i % songs))).Build()).ToArray();
    }

    public static RecapPlayerBuilder PlayingInSessions(params Chart[][] sessions)
    {
        return new RecapPlayerBuilder().Played(sessions.SelectMany((charts, day) => charts.Select(chart => new RecapPlayBuilder().On(chart))
            .InSessionsOf(100, AMondayEvening.AddDays(day))));
    }

    public static RecapPlayerBuilder SeenWhole(this RecapPlayerBuilder player, IReadOnlyList<RecapPlay> plays)
    {
        return player.Played(plays).Importing(PlayerOnMix.SessionsOf(plays)
            .Select(session => session[^1].At.AddMinutes(20)).ToArray());
    }
}
