using System;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Tests.TestData;

internal sealed class RecapPlayBuilder
{
    private Chart _chart = new ChartBuilder().Build();
    private DateTimeOffset _at = new(2026, 10, 3, 19, 0, 0, TimeSpan.Zero);
    private bool _hasADate = true;
    private bool _isFromAnImport = true;
    private int? _score = 950_000;
    private PhoenixPlate? _plate;
    private bool _isBroken;
    private bool _isStageBroken;
    private bool _isWalkOff;
    private bool _isNonLifebarBreak;
    private JudgementCounts? _judgements;
    private PhoenixLetterGrade? _stoppedForGrade;
    private PhoenixPlate? _stoppedForPlate;

    public RecapPlayBuilder On(Chart chart) { _chart = chart; return this; }
    public RecapPlayBuilder At(DateTimeOffset at) { _at = at; return this; }
    public RecapPlayBuilder WithoutADate() { _hasADate = false; return this; }
    public RecapPlayBuilder SentByATool() { _isFromAnImport = false; return this; }
    public RecapPlayBuilder Scoring(int score) { _score = score; return this; }
    public RecapPlayBuilder WithNoScore() { _score = null; return this; }
    public RecapPlayBuilder WithPlate(PhoenixPlate plate) { _plate = plate; return this; }

    public RecapPlayBuilder Judged(int perfects = 900, int greats = 60, int goods = 20, int bads = 10, int misses = 10, int? maxCombo = null)
    {
        _judgements = new JudgementCounts(perfects, greats, goods, bads, misses, maxCombo);
        return this;
    }

    public RecapPlayBuilder Failed() { _isBroken = true; return this; }

    public RecapPlayBuilder CutShort() { _isStageBroken = true; return WithNoScore().Failed(); }

    public RecapPlayBuilder WalkedOff() { _isWalkOff = true; return CutShort(); }

    public RecapPlayBuilder Stopped(PhoenixLetterGrade? forGrade = null, PhoenixPlate? forPlate = null)
    {
        (_isNonLifebarBreak, _stoppedForGrade, _stoppedForPlate) = (true, forGrade, forPlate);
        return CutShort();
    }

    public RecapPlay Build()
    {
        return new RecapPlay(_chart, _at, _hasADate, _score, _plate, _isBroken, _isStageBroken, _isWalkOff,
            _isNonLifebarBreak, _judgements)
        {
            IsFromAnImport = _isFromAnImport, StoppedForGrade = _stoppedForGrade, StoppedForPlate = _stoppedForPlate
        };
    }

    public static implicit operator RecapPlay(RecapPlayBuilder b) => b.Build();
}
