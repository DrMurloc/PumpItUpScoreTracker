using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;

namespace ScoreTracker.Tests.TestHelpers;

internal sealed class AMadeUpDeck(params Chart[] chartsOfTheGame)
{
    public static readonly WhatHappened Marathon = new WhatHappened.TheMarathon(Array.Empty<DateOnly>());

    private readonly Dictionary<Achievement2026, Deed> _achievements = new();
    private readonly List<(Badge2026 Badge, double Value, int Behind)> _badges = new();
    private readonly EverybodyBuilder _everybody = new();
    private readonly Dictionary<Achievement2026, int> _holders = new();
    private ChosenType? _type;
    private WhatHappened _what = Marathon;

    public AMadeUpDeck Of(PlayerType2026 type, Badge2026? behind = null) { _type = new ChosenType(type, behind); return this; }

    public AMadeUpDeck After(WhatHappened what) { _what = what; return this; }

    public AMadeUpDeck Beside(params RecapPlayer[] others) { _everybody.With(others); return this; }

    public AMadeUpDeck Holding(Badge2026 badge, double value = .5, int behind = 10)
    {
        _badges.Add((badge, value, behind));
        return this;
    }

    public AMadeUpDeck Having(Achievement2026 achievement, Deed did, int holders = 100)
    {
        _achievements[achievement] = did;
        _holders[achievement] = holders;
        return this;
    }

    public Lines Lines(RecapPlayer player)
    {
        var strangers = Enumerable.Range(0, _holders.Values.Concat(_badges.Select(badge => badge.Behind)).DefaultIfEmpty(0).Max())
            .Select(_ => new RecapPlayerBuilder().Played(AMadeUpYear.Charts(1, 1)[0], AMadeUpYear.AMondayEvening).Build()).ToArray();
        var all = _everybody.WithCharts(chartsOfTheGame).With(strangers).With(player).Build();
        var crowd = new Crowd(all);
        var others = new Others(all, crowd, all.Players.ToDictionary(one => one.Id,
            _ => (IReadOnlyDictionary<Badge2026, MeasuredBadge>)new Dictionary<Badge2026, MeasuredBadge>()), AMadeUpYear.InDecember);
        var counted = strangers.Select((stranger, i) => (
            Person: new PlayersNumbers(stranger.Holding(crowd, _badges.Where(badge => i < badge.Behind)
                .Select(badge => (badge.Badge, WorseThan(badge.Value, badge.Badge))).ToArray()), others, all.BestPasses[MixEnum.Phoenix2]),
            Achievements: (IReadOnlyDictionary<Achievement2026, Deed>)_holders.Where(held => i < held.Value)
                .ToDictionary(held => held.Key, _ => new Deed()),
            Who: new WhoTheyAre(null, Marathon))).ToArray();
        var morning = new Morning(all, new Compared(all, others, counted.Select(one => one.Person).ToArray()), counted);
        return new Lines(new TheirYear(player.Holding(crowd, _badges.Select(badge => (badge.Badge, badge.Value)).ToArray())),
            _type, _what, _achievements, morning);
    }

    public IReadOnlyList<Proof> CardOf(RecapPlayer player, Told? told = null)
    {
        return new TheCard(Lines(player), told ?? new Told()).PutTogether().Proofs;
    }

    public IReadOnlyList<MoreDoor> DoorsOf(RecapPlayer player, Told? told = null)
    {
        var lines = Lines(player);
        return new TheDoors(lines, told ?? new Told()).Open()?.Doors ?? Array.Empty<MoreDoor>();
    }

    private static double WorseThan(double value, Badge2026 badge)
    {
        return Badges.All[badge].Bar.PutsAhead(value, value - .1) ? value - .1 : value + .1;
    }

    public static Chart ChartOf(string song, int level, ChartType type = ChartType.Single)
    {
        return new ChartBuilder().WithSongName(song).WithType(type).WithLevel(level).WithNoteCount(1000).Build();
    }
}
