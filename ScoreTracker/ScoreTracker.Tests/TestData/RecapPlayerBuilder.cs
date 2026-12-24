using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Tests.TestData;

internal sealed class RecapPlayerBuilder
{
    private readonly Dictionary<MixEnum, List<AccountPlacement>> _places = new();
    private readonly Dictionary<MixEnum, Dictionary<Guid, PassedChart>> _passed = new();
    private readonly Dictionary<MixEnum, List<RecapPlay>> _plays = new();
    private Guid _id = Guid.NewGuid();
    private bool _isSecondAccount;

    public RecapPlayerBuilder WithId(Guid id) { _id = id; return this; }
    public RecapPlayerBuilder AsSecondAccount() { _isSecondAccount = true; return this; }

    public RecapPlayerBuilder Played(Chart chart, DateTimeOffset at, bool hasADate = true, int? score = 950_000,
        bool isBroken = false, MixEnum mix = MixEnum.Phoenix2)
    {
        ListOf(_plays, mix).Add(new RecapPlay(chart, at, hasADate, score, null, isBroken, false, false, false, null));
        return this;
    }

    public RecapPlayerBuilder Passed(Chart chart, int? best = 950_000, MixEnum mix = MixEnum.Phoenix2)
    {
        if (!_passed.TryGetValue(mix, out var passed)) _passed[mix] = passed = new Dictionary<Guid, PassedChart>();
        passed[chart.Id] = new PassedChart(chart, best, null);
        return this;
    }

    public RecapPlayerBuilder Placed(Chart chart, int place, int names = 300, int namesInFirst = 1,
        MixEnum mix = MixEnum.Phoenix2)
    {
        ListOf(_places, mix).Add(new AccountPlacement(_id, chart.Id, place, names, namesInFirst));
        return this;
    }

    public RecapPlayer Build()
    {
        return new RecapPlayer(_id, _isSecondAccount, new PlayerScores(
                _plays.Keys.Union(_passed.Keys).ToDictionary(mix => mix, mix => new PlayerOnMix(mix,
                    _plays.GetValueOrDefault(mix) ?? new List<RecapPlay>(),
                    _passed.GetValueOrDefault(mix) ?? new Dictionary<Guid, PassedChart>())),
                Array.Empty<KeptRecord>(), new Dictionary<Guid, int?>(), true),
            null, Array.Empty<DateTimeOffset>(),
            _places.ToDictionary(mix => mix.Key, mix => (IReadOnlyList<AccountPlacement>)mix.Value),
            Array.Empty<DayEntry>(), null, null, false);
    }

    public static implicit operator RecapPlayer(RecapPlayerBuilder b) => b.Build();

    private static List<T> ListOf<T>(Dictionary<MixEnum, List<T>> lists, MixEnum mix)
    {
        if (!lists.TryGetValue(mix, out var list)) lists[mix] = list = new List<T>();
        return list;
    }
}
