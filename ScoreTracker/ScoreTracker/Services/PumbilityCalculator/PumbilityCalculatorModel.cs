using System.Text.Json;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services.PumbilityCalculator;

public sealed class PumbilityCalculatorModel
{
    public const int RampSteps = 10;

    public static readonly int PhoenixCoOpBase =
        (int)ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix, true).CoOpBaseRating;

    public static readonly int Phoenix2CoOpBase =
        (int)ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, true).CoOpBaseRating;

    public const int LowestPricedLevel = 10;

    private static readonly PhoenixLetterGrade[] Grades = Enum.GetValues<PhoenixLetterGrade>();
    private static readonly PhoenixPlate[] Plates = Enum.GetValues<PhoenixPlate>();

    private PumbilityCalculatorModel(MixEnum mix, ScoringConfiguration scoring, PhoenixLetterGrade anchor,
        IReadOnlyList<PumbilityCalculatorTypeView> types, PumbilityGradeTable grades, PumbilityPlateTable? plates,
        IReadOnlyList<int> unreadLevels, IReadOnlyList<PumbilityWorkedExample> examples, int coOpChartCount)
    {
        CoOpChartCount = coOpChartCount;
        Mix = mix;
        Scoring = scoring;
        AnchorGrade = anchor;
        Types = types;
        GradeTable = grades;
        PlateTable = plates;
        UnreadLevels = unreadLevels;
        Examples = examples;
    }

    public MixEnum Mix { get; }
    public ScoringConfiguration Scoring { get; }

    public PhoenixLetterGrade AnchorGrade { get; }

    public bool HasTypes => Types.Count > 1;

    public bool HasPlates => PlateTable != null;

    public IReadOnlyList<PumbilityCalculatorTypeView> Types { get; }
    public PumbilityGradeTable GradeTable { get; }
    public PumbilityPlateTable? PlateTable { get; }

    public IReadOnlyList<int> UnreadLevels { get; }

    public IReadOnlyList<PumbilityWorkedExample> Examples { get; }

    public int CoOpChartCount { get; }

    public PumbilityCalculatorTypeView this[ChartType type] => Types.First(t => t.Type == type);

    public static PumbilityCalculatorModel For(MixEnum mix,
        IReadOnlyDictionary<(ChartType Type, int Level), int> chartCounts)
    {
        var scoring = ScoringConfiguration.PumbilityScoring(mix, false);
        var anchor = PumbilityLevelEquivalence.AnchorGrade(mix);
        var typesToRender = mix == MixEnum.Phoenix2
            ? new[] { ChartType.Single, ChartType.Double }
            : new[] { ChartType.Single };
        var unread = mix == MixEnum.Phoenix2 ? new[] { 28, 29 } : Array.Empty<int>();
        var types = typesToRender.Select(t => BuildType(mix, scoring, t, anchor, chartCounts, unread)).ToArray();

        var grades = new PumbilityGradeTable(
            Grades.ToDictionary(g => g, g => scoring.LetterGradeModifierFor(g, ChartType.Double)),
            Grades.Where(g => Differs(scoring.LetterGradeModifierFor(g, ChartType.Single),
                    scoring.LetterGradeModifierFor(g, ChartType.Double)))
                .ToDictionary(g => g, g => scoring.LetterGradeModifierFor(g, ChartType.Single)),
            Grades.ToDictionary(g => g, g => (int)g.GetMinimumScoreFor(mix)));

        var plates = mix == MixEnum.Phoenix2
            ? new PumbilityPlateTable(
                Plates.ToDictionary(p => p, p => scoring.PlateModifierFor(p, ChartType.Double)),
                Plates.Where(p => Differs(scoring.PlateModifierFor(p, ChartType.Single),
                        scoring.PlateModifierFor(p, ChartType.Double)))
                    .ToDictionary(p => p, p => scoring.PlateModifierFor(p, ChartType.Single)))
            : null;

        return new PumbilityCalculatorModel(mix, scoring, anchor, types, grades, plates, unread,
            BuildExamples(mix, scoring), chartCounts.Where(kv => kv.Key.Type == ChartType.CoOp).Sum(kv => kv.Value));
    }

    private static bool Differs(double singles, double doubles)
    {
        return Math.Abs(singles - doubles) > 1e-9;
    }

    private static PumbilityCalculatorTypeView BuildType(MixEnum mix, ScoringConfiguration scoring, ChartType type,
        PhoenixLetterGrade anchor, IReadOnlyDictionary<(ChartType, int), int> chartCounts, int[] unread)
    {
        var top = chartCounts.Where(kv => kv.Key.Item1 is ChartType.Single or ChartType.Double)
            .Where(kv => kv.Key.Item1 == type || mix != MixEnum.Phoenix2)
            .Select(kv => kv.Key.Item2).DefaultIfEmpty((int)DifficultyLevel.Max).Max();
        top = Math.Clamp(top, LowestPricedLevel, (int)DifficultyLevel.Max);

        var anchorIx = Array.IndexOf(Grades, anchor);
        var rulerFrom = Math.Max(0, anchorIx - 2);
        var rows = new List<PumbilityLevelRow>();
        for (var level = top; level >= LowestPricedLevel; level--)
        {
            var difficulty = DifficultyLevel.From(level);
            var cells = Grades.Select(g =>
            {
                var value = PumbilityLevelEquivalence.ValueAt(scoring, type, difficulty, g);
                return new PumbilityValueCell(g, value, PumbilityLevelEquivalence.EquivalentLevel(scoring, type, value));
            }).ToArray();
            var points = cells.Skip(rulerFrom)
                .Select(c => new PumbilityRulerPoint(c.Grade, c.EquivalentLevel, Array.IndexOf(Grades, c.Grade) <= anchorIx))
                .ToArray();
            var count = mix == MixEnum.Phoenix2
                ? chartCounts.GetValueOrDefault((type, level))
                : chartCounts.Where(kv => kv.Key.Item2 == level && kv.Key.Item1 is ChartType.Single or ChartType.Double)
                    .Sum(kv => kv.Value);
            var pricedBase = mix == MixEnum.Phoenix2
                ? ScoringConfiguration.Phoenix2PricedBase(type, difficulty)
                : difficulty.BaseRating;
            rows.Add(new PumbilityLevelRow(level, pricedBase, count, cells, points, unread.Contains(level)));
        }

        var axisMin = (int)Math.Floor(rows.SelectMany(r => r.RulerPoints).Min(p => p.EquivalentLevel));
        var axisMax = (int)Math.Ceiling(rows.SelectMany(r => r.RulerPoints).Max(p => p.EquivalentLevel));
        if (axisMax <= axisMin) axisMax = axisMin + 1;

        return new PumbilityCalculatorTypeView(type, rows, axisMin, axisMax,
            BuildConstantsJson(mix, scoring, type, anchor, rows));
    }

    private static IReadOnlyList<PumbilityWorkedExample> BuildExamples(MixEnum mix, ScoringConfiguration scoring)
    {
        var picks = new (ChartType Type, int Level, PhoenixLetterGrade Grade, PhoenixPlate Plate)[]
        {
            (ChartType.Double, 24, PhoenixLetterGrade.S, PhoenixPlate.MarvelousGame),
            (ChartType.Single, 17, PhoenixLetterGrade.AA, PhoenixPlate.FairGame),
            (ChartType.Single, 22, PhoenixLetterGrade.SSSPlus, PhoenixPlate.PerfectGame),
            (ChartType.Double, 10, PhoenixLetterGrade.APlus, PhoenixPlate.RoughGame)
        };
        return picks.Select(p =>
        {
            var level = DifficultyLevel.From(p.Level);
            var score = p.Grade == PhoenixLetterGrade.SSSPlus && p.Plate == PhoenixPlate.PerfectGame
                ? (PhoenixScore)1_000_000
                : p.Grade.GetMinimumScoreFor(mix);
            var gradeMultiplier = scoring.LetterGradeModifierFor(p.Grade, p.Type);
            var plateBonus = mix == MixEnum.Phoenix2 ? scoring.PlateModifierFor(p.Plate, p.Type) : 0;
            var pricedBase = mix == MixEnum.Phoenix2
                ? ScoringConfiguration.Phoenix2PricedBase(p.Type, level)
                : level.BaseRating;
            return new PumbilityWorkedExample(p.Type, p.Level, p.Grade, p.Plate, pricedBase, gradeMultiplier,
                plateBonus, scoring.GetScore(p.Type, level, score, p.Plate));
        }).ToArray();
    }

    private static string BuildConstantsJson(MixEnum mix, ScoringConfiguration scoring, ChartType type,
        PhoenixLetterGrade anchor, IReadOnlyList<PumbilityLevelRow> rows)
    {
        var payload = new
        {
            mix = mix.ToString(),
            type = type.ToString(),
            prefix = mix == MixEnum.Phoenix2 ? type.GetShortHand() : string.Empty,
            additive = mix == MixEnum.Phoenix2,
            singlesUp = mix == MixEnum.Phoenix2 && type == ChartType.Single,
            anchorGrade = anchor.GetName(),
            levels = rows.OrderBy(r => r.Level).ToDictionary(r => r.Level.ToString(), r => r.PricedBase),
            grades = Grades.ToDictionary(g => g.GetName(), g => scoring.LetterGradeModifierFor(g, type)),
            plates = Plates.ToDictionary(p => p.GetShorthand(),
                p => mix == MixEnum.Phoenix2 ? scoring.PlateModifierFor(p, type) : 1.0),
            floors = Grades.ToDictionary(g => g.GetName(), g => (int)g.GetMinimumScoreFor(mix))
        };
        return JsonSerializer.Serialize(payload);
    }

    public static int RampStep(PumbilityCalculatorTypeView type, double equivalentLevel)
    {
        var fraction = (equivalentLevel - type.AxisMin) / (type.AxisMax - type.AxisMin);
        return Math.Clamp((int)Math.Floor(fraction * RampSteps), 0, RampSteps - 1);
    }
}

public sealed record PumbilityCalculatorTypeView(ChartType Type, IReadOnlyList<PumbilityLevelRow> Levels, int AxisMin,
    int AxisMax, string ConstantsJson);

public sealed record PumbilityLevelRow(int Level, int PricedBase, int ChartCount, IReadOnlyList<PumbilityValueCell> Cells,
    IReadOnlyList<PumbilityRulerPoint> RulerPoints, bool BaseIsExtrapolated)
{
    public double LevelsBought => RulerPoints[^1].EquivalentLevel - Level;
}

public sealed record PumbilityValueCell(PhoenixLetterGrade Grade, double Value, double EquivalentLevel);

public sealed record PumbilityRulerPoint(PhoenixLetterGrade Grade, double EquivalentLevel, bool BelowAnchor);

public sealed record PumbilityWorkedExample(ChartType Type, int Level, PhoenixLetterGrade Grade, PhoenixPlate Plate,
    int PricedBase, double GradeMultiplier, double PlateBonus, double Value);

public sealed record PumbilityGradeTable(IReadOnlyDictionary<PhoenixLetterGrade, double> Doubles,
    IReadOnlyDictionary<PhoenixLetterGrade, double> SinglesOverrides, IReadOnlyDictionary<PhoenixLetterGrade, int> Floors);

public sealed record PumbilityPlateTable(IReadOnlyDictionary<PhoenixPlate, double> Doubles,
    IReadOnlyDictionary<PhoenixPlate, double> SinglesOverrides);
