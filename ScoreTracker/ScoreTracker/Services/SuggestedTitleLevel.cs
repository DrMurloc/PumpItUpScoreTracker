using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services;

public sealed record SuggestedRung(
    IReadOnlyList<string> Folders,
    PhoenixLetterGrade Grade,
    bool OrBetter,
    bool Reachable);

public sealed record SuggestedLevel(IReadOnlyList<SuggestedRung> Rungs, PhoenixPlate Plate);

public static class SuggestedTitleLevel
{
    private static readonly PhoenixLetterGrade[] ReferenceGrades =
    {
        PhoenixLetterGrade.SSSPlus,
        PhoenixLetterGrade.SS,
        PhoenixLetterGrade.AAA
    };

    private const PhoenixPlate ReferencePlate = PhoenixPlate.TalentedGame;

    private const int PoolSize = 50;

    private const int LowestScoringLevel = 10;

    public static SuggestedLevel? For(Title title)
    {
        if (title is not Phoenix2PumbilityTitle pumbility) return null;

        var config = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);

        var types = pumbility.Pool switch
        {
            PumbilityPool.Singles => new[] { ChartType.Single },
            PumbilityPool.Doubles => new[] { ChartType.Double },
            _ => new[] { ChartType.Single, ChartType.Double }
        };

        var rungs = ReferenceGrades
            .Select(grade => RungFor(config, types, title.CompletionRequired, grade))
            .ToArray();

        if (rungs.All(r => !r.Reachable)) return null;

        return new SuggestedLevel(Merge(rungs), ReferencePlate);
    }

    private static SuggestedRung RungFor(
        ScoringConfiguration config,
        IReadOnlyList<ChartType> types,
        int threshold,
        PhoenixLetterGrade grade)
    {
        var folders = types
            .Select(type => Folder(type, threshold,
                config.LetterGradeModifierFor(grade, type) + config.PlateModifierFor(ReferencePlate, type)))
            .ToArray();

        var reachable = folders.All(f => f != null);
        var named = types
            .Select((type, i) => folders[i] ?? $"{type.GetShortHand()}{(int)DifficultyLevel.Max}")
            .ToArray();

        return new SuggestedRung(named, grade, false, reachable);
    }

    private static IReadOnlyList<SuggestedRung> Merge(IReadOnlyList<SuggestedRung> rungs)
    {
        var merged = new List<SuggestedRung>();
        foreach (var rung in rungs)
        {
            var previous = merged.Count == 0 ? null : merged[^1];
            if (previous is { Reachable: true } && rung.Reachable && previous.Folders.SequenceEqual(rung.Folders))
            {
                merged[^1] = previous with { Grade = rung.Grade, OrBetter = true };
                continue;
            }

            merged.Add(rung);
        }

        return merged;
    }

    private static string? Folder(ChartType type, int threshold, double perChart)
    {
        for (var level = LowestScoringLevel; level <= (int)DifficultyLevel.Max; level++)
        {
            var pool = PoolSize *
                       ScoringConfiguration.Phoenix2PricedBase(type, DifficultyLevel.From(level)) * perChart;
            if (pool >= threshold) return $"{type.GetShortHand()}{level}";
        }

        return null;
    }
}
