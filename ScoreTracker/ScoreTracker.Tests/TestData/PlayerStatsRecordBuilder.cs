using System;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Tests.TestData;

internal sealed class PlayerStatsRecordBuilder
{
    private Guid _userId = Guid.NewGuid();
    private int _totalRating;
    private int _passes = 50;
    private double _coOpRating;
    private double _pumbility;
    private int _averageScore = 975_000;
    private double _singles;
    private double _doubles;
    private double _competitiveLevel = 20;
    private double _singlesLevel = 20;
    private double _doublesLevel = 20;

    public PlayerStatsRecordBuilder WithUserId(Guid userId) { _userId = userId; return this; }

    public PlayerStatsRecordBuilder WithPumbility(double all, double singles = 0, double doubles = 0)
    {
        (_pumbility, _singles, _doubles) = (all, singles, doubles);
        return this;
    }

    public PlayerStatsRecordBuilder WithAverageScore(int score) { _averageScore = score; return this; }

    public PlayerStatsRecordBuilder WithTotalRating(int total, double coOps = 0)
    {
        (_totalRating, _coOpRating) = (total, coOps);
        return this;
    }

    public PlayerStatsRecordBuilder WithPasses(int passes) { _passes = passes; return this; }

    public PlayerStatsRecordBuilder WithCompetitiveLevels(double all, double singles, double doubles)
    {
        (_competitiveLevel, _singlesLevel, _doublesLevel) = (all, singles, doubles);
        return this;
    }

    public PlayerStatsRecord Build() => new(_userId, _totalRating, 20, _passes, _coOpRating, 0, _pumbility,
        _averageScore, 20, _singles, 0, 20, _doubles, 0, 20, _competitiveLevel, _singlesLevel, _doublesLevel);
}
