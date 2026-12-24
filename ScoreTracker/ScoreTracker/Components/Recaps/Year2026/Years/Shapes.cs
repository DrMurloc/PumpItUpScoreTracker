using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class Shapes
{
    public static YearDrawing Of(WhatHappened what, Stage stage)
    {
        return what switch
        {
            WhatHappened.TheDebut year => DebutShape.Draw(stage, year.ByDay),
            WhatHappened.NewGround year => NewGroundShape.Draw(stage, year.PassedCharts - year.NewCharts, year.NewCharts),
            WhatHappened.NewGroundOnPhoenix => NewGroundShape.Draw(stage, 0, 0),
            WhatHappened.TheRebuild year => RebuildShape.Draw(stage, year.ByDay),
            WhatHappened.TheHoldout year => HoldoutShape.Draw(stage, year.DaysOnPhoenix, year.Since?.Days),
            WhatHappened.TheBreakthrough year => BreakthroughShape.Draw(stage, year.Now - year.Before,
                ShareOf(year.Day, year.FirstDay, year.LastDay)),
            WhatHappened.TheBreakthroughOnPhoenix year => BreakthroughShape.Draw(stage, year.Now - year.Before, null),
            WhatHappened.TheLastDance year => LastDanceShape.Draw(stage, year.DaysOnPhoenix),
            WhatHappened.TheClimb year => ClimbShape.Draw(stage, year.From, year.To, year.ByDay),
            WhatHappened.TheClimbOnPhoenix => ClimbShape.Draw(stage, 0, 4, Array.Empty<HardestOfADay>()),
            WhatHappened.TheComeback year => ComebackShape.Draw(stage, ShareOf(year.BackOn, year.FirstDay, year.LastDay)),
            WhatHappened.TheUpgrade year => UpgradeShape.Draw(stage, year.PointsGained),
            WhatHappened.TheUpgradeOnPhoenix => UpgradeShape.Draw(stage, Array.Empty<int>()),
            WhatHappened.TheGrudgeMatch year => GrudgeMatchShape.Draw(stage, year.Passes),
            WhatHappened.TheMarathon year => MarathonShape.Draw(stage, year.Days),
            WhatHappened.TheCameo year => CameoShape.Draw(stage, year.Sessions ?? 2, year.WentBackToPhoenix),
            WhatHappened.TheCrossover => CrossoverShape.Draw(stage),
            _ => throw new ArgumentOutOfRangeException(nameof(what), what, null)
        };
    }

    private static double? ShareOf(DateOnly? day, DateOnly? first, DateOnly? last)
    {
        return day is { } here && first is { } from && last is { } to
            ? (double)(here.DayNumber - from.DayNumber) / Math.Max(1, to.DayNumber - from.DayNumber)
            : null;
    }
}
