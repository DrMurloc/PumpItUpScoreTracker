using System.Text.Json.Serialization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public abstract record WhatHappened([property: JsonIgnore] KindOfYear2026 Kind)
{
    public static readonly DateOnly Phoenix2CameOut = new(2026, 6, 25);

    public sealed record TheDebut(IReadOnlyList<SoFar> ByDay) : WhatHappened(KindOfYear2026.TheDebut)
    {
        public bool WasHereBefore { get; init; }

        public FirstPlay? FirstPlay { get; init; }

        public int? PlaceAmongRisePlayers { get; init; }
    }

    public sealed record NewGround(int NewCharts, int PassedCharts) : WhatHappened(KindOfYear2026.NewGround);

    public sealed record NewGroundOnPhoenix(int NewCharts, int? ScoredCharts) : WhatHappened(KindOfYear2026.NewGround);

    public sealed record TheRebuild(int WonBack, int Better, IReadOnlyList<SoFar> ByDay)
        : WhatHappened(KindOfYear2026.TheRebuild);

    public sealed record TheHoldout(IReadOnlyList<DateOnly> DaysOnPhoenix, PlaysSince? Since, int? ScoredCharts)
        : WhatHappened(KindOfYear2026.TheHoldout);

    public sealed record TheBreakthrough(ChartType Type, int Before, int Now, Guid FirstChartId, DateOnly? Day,
        DateOnly? FirstDay, DateOnly? LastDay) : WhatHappened(KindOfYear2026.TheBreakthrough);

    public sealed record TheBreakthroughOnPhoenix(ChartType Type, int Before, int Now, int? ScoredCharts)
        : WhatHappened(KindOfYear2026.TheBreakthrough)
    {
        public Guid? FirstChartWhenNotTheirHardestOfAll { get; init; }
    }

    public sealed record TheLastDance(DateOnly LastSeen, int? PassedCharts, int? ScoredCharts, int DaysOnPhoenix)
        : WhatHappened(KindOfYear2026.TheLastDance);

    public sealed record TheClimb(ChartType Type, int From, int To, IReadOnlyList<HardestOfADay> ByDay)
        : WhatHappened(KindOfYear2026.TheClimb);

    public sealed record TheClimbOnPhoenix(double From, double To, int? ScoredCharts)
        : WhatHappened(KindOfYear2026.TheClimb);

    public sealed record TheComeback(int DaysAway, DateOnly BackOn, int PlaysSince, DateOnly FirstDay, DateOnly LastDay)
        : WhatHappened(KindOfYear2026.TheComeback);

    public sealed record TheUpgrade(int ReplayedCharts, int BeatenScores, IReadOnlyList<int> PointsGained)
        : WhatHappened(KindOfYear2026.TheUpgrade);

    public sealed record TheUpgradeOnPhoenix(int BeatenScores, int? ScoredCharts)
        : WhatHappened(KindOfYear2026.TheUpgrade);

    public sealed record TheGrudgeMatch(Guid ChartId, IReadOnlyList<bool> Passes)
        : WhatHappened(KindOfYear2026.TheGrudgeMatch);

    public sealed record TheMarathon(IReadOnlyList<DateOnly> Days) : WhatHappened(KindOfYear2026.TheMarathon);

    public sealed record TheCameo(int Songs, int? Sessions, int? PhoenixPasses, bool WentBackToPhoenix)
        : WhatHappened(KindOfYear2026.TheCameo);

    public sealed record TheCrossover(int ChartsOnRise, bool PlayedOnAPadToo)
        : WhatHappened(KindOfYear2026.TheCrossover);
}

[ExcludeFromCodeCoverage]
public sealed record SoFar(DateOnly Day, int Count);

[ExcludeFromCodeCoverage]
public sealed record FirstPlay(Guid ChartId, DateOnly Day);

[ExcludeFromCodeCoverage]
public sealed record PlaysSince(int Plays, int Days);

[ExcludeFromCodeCoverage]
public sealed record HardestOfADay(DateOnly Day, int Level);
