using System;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Tests.TestData;

internal sealed class PlayBuilder
{
    private Guid _userId = Guid.NewGuid();
    private MixEnum _mix = MixEnum.Phoenix2;
    private Guid _chartId = Guid.NewGuid();
    private DateTimeOffset _at = new(2026, 12, 4, 17, 0, 0, TimeSpan.Zero);
    private string _source = ScoreJournalEntry.OfficialImportSource;
    private PhoenixScore? _score = 950_000;
    private PhoenixPlate? _plate = PhoenixPlate.FairGame;
    private bool _isBroken;
    private bool _isStageBroken;
    private JudgementCounts? _judgements;
    private Guid? _sessionId;
    private bool _isRecord;

    public PlayBuilder By(Guid userId) { _userId = userId; return this; }
    public PlayBuilder Playing(MixEnum mix) { _mix = mix; return this; }
    public PlayBuilder On(Guid chartId) { _chartId = chartId; return this; }
    public PlayBuilder On(Chart chart) { return On(chart.Id); }
    public PlayBuilder At(DateTimeOffset at) { _at = at; return this; }
    public PlayBuilder From(string source) { _source = source; return this; }
    public PlayBuilder In(Guid sessionId) { _sessionId = sessionId; return this; }
    public PlayBuilder Scoring(int score) { _score = score; return this; }
    public PlayBuilder WithNoScore() { _score = null; _plate = null; return this; }
    public PlayBuilder WithPlate(PhoenixPlate plate) { _plate = plate; return this; }
    public PlayBuilder Judged(JudgementCounts judgements) { _judgements = judgements; return this; }
    public PlayBuilder Judged() { return Judged(new JudgementCounts(900, 40, 5, 2, 3)); }
    public PlayBuilder Broken() { _isBroken = true; _plate = null; return this; }
    public PlayBuilder StageBroken() { _isStageBroken = true; _score = null; return Broken(); }

    public PlayBuilder AsTheRecord() { _isRecord = true; return this; }

    public ScoreJournalEntry Build() => new(_at, _source, _userId, _chartId, _score, _plate, _isBroken,
        _mix, _sessionId, _judgements, IsBest: _isRecord, IsStageBroken: _isStageBroken);

    public static implicit operator ScoreJournalEntry(PlayBuilder b) => b.Build();
}
