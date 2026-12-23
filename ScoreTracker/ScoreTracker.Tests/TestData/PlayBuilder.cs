using System;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Tests.TestData;

internal sealed class PlayBuilder
{
    private Guid _chartId = Guid.NewGuid();
    private DateTimeOffset _at = new(2026, 12, 4, 17, 0, 0, TimeSpan.Zero);
    private string _source = ScoreJournalEntry.OfficialImportSource;
    private PhoenixScore? _score = 950_000;
    private PhoenixPlate? _plate = PhoenixPlate.FairGame;
    private bool _isBroken;
    private bool _isStageBroken;
    private JudgementCounts? _judgements;
    private Guid? _sessionId;

    public PlayBuilder On(Guid chartId) { _chartId = chartId; return this; }
    public PlayBuilder On(Chart chart) { return On(chart.Id); }
    public PlayBuilder At(DateTimeOffset at) { _at = at; return this; }
    public PlayBuilder From(string source) { _source = source; return this; }
    public PlayBuilder In(Guid sessionId) { _sessionId = sessionId; return this; }
    public PlayBuilder Scoring(int score) { _score = score; return this; }
    public PlayBuilder WithPlate(PhoenixPlate plate) { _plate = plate; return this; }
    public PlayBuilder Judged(JudgementCounts judgements) { _judgements = judgements; return this; }
    public PlayBuilder Judged() { return Judged(new JudgementCounts(900, 40, 5, 2, 3)); }
    public PlayBuilder Broken() { _isBroken = true; _plate = null; return this; }
    public PlayBuilder StageBroken() { _isStageBroken = true; _score = null; return Broken(); }

    public ScoreJournalEntry Build() => new(_at, _source, Guid.NewGuid(), _chartId, _score, _plate, _isBroken,
        MixEnum.Phoenix2, _sessionId, _judgements, IsBest: false, IsStageBroken: _isStageBroken);

    public static implicit operator ScoreJournalEntry(PlayBuilder b) => b.Build();
}
