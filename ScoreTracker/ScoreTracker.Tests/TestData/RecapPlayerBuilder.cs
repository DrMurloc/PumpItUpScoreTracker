using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Tests.TestData;

internal sealed class RecapPlayerBuilder
{
    private readonly Dictionary<MixEnum, List<AccountPlacement>> _places = new();
    private readonly Dictionary<MixEnum, Dictionary<Guid, PassedChart>> _passed = new();
    private readonly Dictionary<MixEnum, List<RecapPlay>> _plays = new();
    private readonly List<DateTimeOffset> _imports = new();
    private readonly List<DayEntry> _dailySteps = new();
    private readonly List<KeptRecord> _olderMixes = new();
    private readonly Dictionary<Guid, int?> _passedOnPhoenixBefore = new();
    private readonly List<Name> _titles = new();
    private readonly HashSet<Guid> _worldBoards = new();
    private Guid _id = Guid.NewGuid();
    private int _worldBoardsOfBefore;
    private Guid? _secondAccountOf;
    private PlayerStatsRecord? _ratings;
    private Name? _country;
    private bool _showsHardmode;
    private DateTimeOffset? _firstSeen;
    private int _seenBefore;
    private readonly List<WeekOnBoards> _weeksOnBoards = new();
    private int _titlesOnPhoenix;
    private RatedOnPhoenix _ratedOnPhoenix = RatedOnPhoenix.Never;
    private readonly List<PlayerOnMix> _onOlderMixes = new();

    public RecapPlayerBuilder WithId(Guid id) { _id = id; return this; }

    public RecapPlayerBuilder AsSecondAccountOf(Guid first) { _secondAccountOf = first; return this; }

    public RecapPlayerBuilder From(Name country) { _country = country; return this; }

    public RecapPlayerBuilder ShowingHardmode() { _showsHardmode = true; return this; }

    public RecapPlayerBuilder Holding(IEnumerable<Name> titles) { _titles.AddRange(titles); return this; }

    public RecapPlayerBuilder FirstSeen(DateTimeOffset at, int before = 0) { (_firstSeen, _seenBefore) = (at, before); return this; }

    public RecapPlayerBuilder OnBoardsIn(DateTimeOffset week, int boards, int bestPlace = 300)
    {
        _weeksOnBoards.Add(new WeekOnBoards(_id, week, boards, bestPlace));
        return this;
    }

    public RecapPlayerBuilder WithTitlesOnPhoenix(int titles) { _titlesOnPhoenix = titles; return this; }

    public RecapPlayerBuilder RatedOnPhoenixBefore(DateOnly lastDay, double level, double? now = null, int firstPasses = 0)
    {
        _ratedOnPhoenix = new RatedOnPhoenix(new Rated(lastDay, level, 100),
            now is { } since ? new Rated(new DateOnly(2026, 11, 2), since, 100 + firstPasses) : null);
        return this;
    }

    public RecapPlayerBuilder WithAScoreOn(MixEnum olderMix, Chart chart, bool isBroken = false)
    {
        _olderMixes.Add(new KeptRecord(_id, olderMix, chart.Id, null, null, isBroken, new DateTimeOffset(2022, 5, 1, 0, 0, 0, TimeSpan.Zero)));
        return this;
    }

    public RecapPlayerBuilder PlayedThisYearOn(MixEnum olderMix, params RecapPlay[] plays)
    {
        _onOlderMixes.Add(new PlayerOnMix(olderMix, plays, new Dictionary<Guid, PassedChart>()));
        return this;
    }

    public RecapPlayerBuilder PassedOnPhoenixBefore(IEnumerable<Chart> charts, int? best = 950_000)
    {
        foreach (var chart in charts) _passedOnPhoenixBefore[chart.Id] = best;
        return this;
    }

    public RecapPlayerBuilder OnWorldBoards(params Guid[] charts) { _worldBoards.UnionWith(charts); return this; }

    public RecapPlayerBuilder OnMoreWorldBoardsBefore(int boards) { _worldBoardsOfBefore = boards; return this; }

    public RecapPlayerBuilder AtLevel(double level)
    {
        _ratings = new PlayerStatsRecordBuilder().WithUserId(_id).WithCompetitiveLevels(level, level, level).Build();
        return this;
    }

    public RecapPlayerBuilder Importing(params DateTimeOffset[] at) { _imports.AddRange(at); return this; }

    public RecapPlayerBuilder OnTheDailyStep(params DateOnly[] days)
    {
        _dailySteps.AddRange(days.Select(day =>
            new DayEntry(_id, day, false, false, Guid.NewGuid(), 950_000, PhoenixPlate.FairGame, false)));
        return this;
    }

    public RecapPlayerBuilder Played(Chart chart, DateTimeOffset at, bool hasADate = true, int? score = 950_000,
        bool isBroken = false, MixEnum mix = MixEnum.Phoenix2)
    {
        return Played(new[] { new RecapPlay(chart, at, hasADate, score, null, isBroken, false, false, false, null) { IsFromAnImport = true } },
            mix);
    }

    public RecapPlayerBuilder Played(IEnumerable<RecapPlay> plays, MixEnum mix = MixEnum.Phoenix2)
    {
        ListOf(_plays, mix).AddRange(plays);
        return this;
    }

    public RecapPlayerBuilder Passed(Chart chart, int? best = 950_000, MixEnum mix = MixEnum.Phoenix2,
        PhoenixPlate? plate = null)
    {
        if (!_passed.TryGetValue(mix, out var passed)) _passed[mix] = passed = new Dictionary<Guid, PassedChart>();
        passed[chart.Id] = new PassedChart(chart, best, plate);
        return this;
    }

    public RecapPlayerBuilder Passed(IEnumerable<Chart> charts, int? best = 950_000, MixEnum mix = MixEnum.Phoenix2)
    {
        return charts.Aggregate(this, (builder, chart) => builder.Passed(chart, best, mix));
    }

    public RecapPlayerBuilder Placed(Chart chart, int place, int names = 300, int namesInFirst = 1,
        MixEnum mix = MixEnum.Phoenix2)
    {
        ListOf(_places, mix).Add(new AccountPlacement(_id, chart.Id, place, names, namesInFirst));
        return this;
    }

    public RecapPlayerBuilder InFirst(Chart chart, int names, params DateTimeOffset[] weeks)
    {
        ListOf(_places, MixEnum.Phoenix2).Add(new AccountPlacement(_id, chart.Id, 1, 300, names) { WeeksInFirst = weeks });
        return this;
    }

    public RecapPlayer Build()
    {
        return new RecapPlayer(_id, _secondAccountOf, new PlayerScores(
                _plays.Keys.Union(_passed.Keys).ToDictionary(mix => mix, mix => new PlayerOnMix(mix,
                    _plays.GetValueOrDefault(mix) ?? new List<RecapPlay>(),
                    _passed.GetValueOrDefault(mix) ?? new Dictionary<Guid, PassedChart>())),
                _olderMixes, _passedOnPhoenixBefore, true),
            null, _imports,
            _places.ToDictionary(mix => mix.Key, mix => (IReadOnlyList<AccountPlacement>)mix.Value),
            _dailySteps, _ratings, _country, _showsHardmode, _titles)
        {
            FirstSeen = _firstSeen, PhoenixRatings = _ratedOnPhoenix, WorldBoards = _worldBoards,
            WorldBoardsOfTheTime = _worldBoards.Count + _worldBoardsOfBefore, SeenBefore = _seenBefore, WeeksOnWorldBoards = _weeksOnBoards,
            TitlesOnPhoenix = _titlesOnPhoenix, OnOlderMixes = _onOlderMixes
        };
    }

    public static implicit operator RecapPlayer(RecapPlayerBuilder b) => b.Build();

    private static List<T> ListOf<T>(Dictionary<MixEnum, List<T>> lists, MixEnum mix)
    {
        if (!lists.TryGetValue(mix, out var list)) lists[mix] = list = new List<T>();
        return list;
    }
}
