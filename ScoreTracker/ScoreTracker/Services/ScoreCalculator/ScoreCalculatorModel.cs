using System.Text.Json;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services.ScoreCalculator;

public sealed class ScoreCalculatorModel
{
    public static readonly int[] CostChartSizes = { 500, 1000, 1500, 2000 };

    public const int DefaultCostChartSize = 1000;

    public const int MinSpreadPlays = 50;

    public const int MinPopulationBests = 20;

    private ScoreCalculatorModel(MixEnum mix, IReadOnlyList<GradeRung> ladder,
        IReadOnlyList<GradeJudgementSpread> spreads, IReadOnlyList<PopulationLevel> population,
        long populationTotal, IReadOnlyDictionary<ChartType, IReadOnlyList<NoteCountLevel>> noteCounts,
        HoldTickProfile holds, string constantsJson)
    {
        Mix = mix;
        Ladder = ladder;
        Spreads = spreads;
        Population = population;
        PopulationTotal = populationTotal;
        NoteCounts = noteCounts;
        Holds = holds;
        ConstantsJson = constantsJson;
    }

    public MixEnum Mix { get; }

    public MixEnum OtherMix => Mix == MixEnum.Phoenix2 ? MixEnum.Phoenix : MixEnum.Phoenix2;

    public IReadOnlyList<GradeRung> Ladder { get; }

    public bool IsMeasured { get; private init; }

    public IReadOnlyList<GradeJudgementSpread> Spreads { get; }

    public IReadOnlyList<PopulationLevel> Population { get; }

    public long PopulationTotal { get; }

    public IReadOnlyDictionary<ChartType, IReadOnlyList<NoteCountLevel>> NoteCounts { get; }

    public HoldTickProfile Holds { get; }

    public string ConstantsJson { get; }

    public static ScoreCalculatorModel For(MixEnum mix, IEnumerable<Chart> charts,
        IEnumerable<Chart> phoenixFallbackCharts, IReadOnlyList<LevelScorePopulation>? population,
        IReadOnlyList<GradeJudgementSpread>? spreads, HoldTickProfile holds)
    {
        var chartArray = charts.Where(c => c.Type is ChartType.Single or ChartType.Double).ToArray();
        var fallbackCounts = mix == MixEnum.Phoenix
            ? new Dictionary<Guid, int>()
            : phoenixFallbackCharts.Where(c => c.NoteCount is > 0)
                .ToDictionary(c => c.Id, c => c.NoteCount!.Value);

        return new ScoreCalculatorModel(
            mix,
            BuildLadder(mix),
            (spreads ?? []).Where(s => s.Plays >= MinSpreadPlays).ToArray(),
            BuildPopulation(mix, population ?? []),
            (population ?? []).Sum(p => (long)p.Total),
            BuildNoteCounts(chartArray, fallbackCounts),
            holds,
            BuildConstantsJson(mix, MixEnum.Phoenix, MixEnum.Phoenix2))
        {
            IsMeasured = population != null && spreads != null
        };
    }

    public sealed record GradeRung(PhoenixLetterGrade Grade, int Floor, int Top, int OtherFloor);

    private static IReadOnlyList<GradeRung> BuildLadder(MixEnum mix)
    {
        var other = mix == MixEnum.Phoenix2 ? MixEnum.Phoenix : MixEnum.Phoenix2;
        return Enum.GetValues<PhoenixLetterGrade>()
            .OrderByDescending(g => (int)g.GetMinimumScoreFor(mix))
            .Select(g => new GradeRung(g, g.GetMinimumScoreFor(mix), g.GetMaximumScoreFor(mix),
                g.GetMinimumScoreFor(other)))
            .ToArray();
    }

    public static readonly PhoenixLetterGrade[] MovedGrades =
        Enum.GetValues<PhoenixLetterGrade>()
            .Where(g => (int)g.GetMinimumScoreFor(MixEnum.Phoenix) !=
                        (int)g.GetMinimumScoreFor(MixEnum.Phoenix2))
            .OrderByDescending(g => (int)g.GetMinimumScoreFor(MixEnum.Phoenix2))
            .ToArray();

    public static int CostOfOneGreat(int notes)
    {
        return 1_000_000 - new ScoreScreen(notes - 1, 1, 0, 0, 0, notes).CalculatePhoenixScore;
    }

    public static int CostOfOneGood(int notes)
    {
        return 1_000_000 - new ScoreScreen(notes - 1, 0, 1, 0, 0, notes - 1).CalculatePhoenixScore;
    }

    public static int CostOfOneBad(int notes)
    {
        return 1_000_000 - new ScoreScreen(notes - 1, 0, 0, 1, 0, notes - 1).CalculatePhoenixScore;
    }

    public static int CostOfOneMissAtTheEdge(int notes)
    {
        return 1_000_000 - new ScoreScreen(notes - 1, 0, 0, 0, 1, notes - 1).CalculatePhoenixScore;
    }

    public static int CostOfOneMissMidCombo(int notes)
    {
        return 1_000_000 - new ScoreScreen(notes - 1, 0, 0, 0, 1, (notes - 1) / 2).CalculatePhoenixScore;
    }

    public static int GreatsAllowedFor(PhoenixLetterGrade grade, MixEnum mix, int notes)
    {
        var floor = (int)grade.GetMinimumScoreFor(mix);
        var low = 0;
        var high = notes;
        while (low < high)
        {
            var candidate = (low + high + 1) / 2;
            if ((int)new ScoreScreen(notes - candidate, candidate, 0, 0, 0, notes).CalculatePhoenixScore >= floor)
                low = candidate;
            else
                high = candidate - 1;
        }

        return low;
    }

    public IEnumerable<GradeRung> BudgetRungs => Ladder.Where(r => r.Floor >= 900_000);

    public sealed record PopulationBand(string Key, int Count, string CoveredGrades);

    public sealed record PopulationLevel(int Level, int Total, IReadOnlyList<PopulationBand> Bands);

    private static readonly (string Key, int Floor, int Ceiling)[] MetalBands =
    {
        ("below", 0, 900_000),
        ("copper", 900_000, 950_000),
        ("silver", 950_000, 970_000),
        ("gold", 970_000, 990_000),
        ("ice", 990_000, 1_000_001)
    };

    private static IReadOnlyList<PopulationLevel> BuildPopulation(MixEnum mix,
        IReadOnlyList<LevelScorePopulation> population)
    {
        return population
            .Where(level => level.Total >= MinPopulationBests)
            .OrderBy(level => level.Level)
            .Select(level => new PopulationLevel(level.Level, level.Total, MetalBands
                .Select(band => new PopulationBand(band.Key, CountIn(level, band.Key),
                    CoveredGrades(mix, band.Floor, band.Ceiling)))
                .ToArray()))
            .ToArray();
    }

    private static int CountIn(LevelScorePopulation level, string bandKey)
    {
        return bandKey switch
        {
            "below" => level.Below900k,
            "copper" => level.From900k,
            "silver" => level.From950k,
            "gold" => level.From970k + level.From980k,
            _ => level.From990k + level.From995k
        };
    }

    public static string CoveredGrades(MixEnum mix, int floor, int ceiling)
    {
        var covered = Enum.GetValues<PhoenixLetterGrade>()
            .Where(g => (int)g.GetMinimumScoreFor(mix) >= floor && (int)g.GetMinimumScoreFor(mix) < ceiling)
            .OrderByDescending(g => (int)g.GetMinimumScoreFor(mix))
            .Select(g => g.GetName())
            .ToArray();
        return string.Join(" · ", covered);
    }

    public static string TopGradeBelowTheLine(MixEnum mix)
    {
        return Enum.GetValues<PhoenixLetterGrade>()
            .Where(g => (int)g.GetMinimumScoreFor(mix) < 900_000)
            .OrderByDescending(g => (int)g.GetMinimumScoreFor(mix))
            .First()
            .GetName();
    }

    public sealed record NoteCountLevel(int Level, int Charts, int Min, int P10, int Median, int P90, int Max);

    private static IReadOnlyDictionary<ChartType, IReadOnlyList<NoteCountLevel>> BuildNoteCounts(
        IReadOnlyList<Chart> charts, IReadOnlyDictionary<Guid, int> fallbackCounts)
    {
        return charts
            .Select(chart => (chart.Type, Level: (int)chart.Level,
                Count: chart.NoteCount
                       ?? (fallbackCounts.TryGetValue(chart.Id, out var fallback) ? fallback : (int?)null)))
            .Where(c => c.Count is > 0)
            .GroupBy(c => c.Type)
            .ToDictionary(
                type => type.Key,
                type => (IReadOnlyList<NoteCountLevel>)type
                    .GroupBy(c => c.Level)
                    .OrderBy(level => level.Key)
                    .Select(level =>
                    {
                        var counts = level.Select(c => c.Count!.Value).OrderBy(v => v).ToArray();
                        return new NoteCountLevel(level.Key, counts.Length, counts[0],
                            Quantile(counts, .1), Quantile(counts, .5), Quantile(counts, .9), counts[^1]);
                    })
                    .ToArray());
    }

    private static int Quantile(int[] sortedValues, double quantile)
    {
        var index = (int)Math.Round(quantile * (sortedValues.Length - 1), MidpointRounding.AwayFromZero);
        return sortedValues[Math.Clamp(index, 0, sortedValues.Length - 1)];
    }

    public static string EngineConstantsJsonFor(MixEnum mix)
    {
        return BuildConstantsJson(mix, mix);
    }

    private static string BuildConstantsJson(MixEnum lettersOf, params MixEnum[] cutoffsOf)
    {
        var letters = PhoenixLetterGradeHelperMethods.LadderFor(lettersOf);
        return JsonSerializer.Serialize(new
        {
            weights = new { perfect = 1.0, great = .6, good = .2, bad = .1, combo = .005, accuracy = .995 },
            gradeImages = letters.ToDictionary(g => g.GetName(), g => ShareCardImages.LetterGrade(g, false, lettersOf)),
            gradeImagesBroken = letters.ToDictionary(g => g.GetName(),
                g => ShareCardImages.LetterGrade(g, true, lettersOf)),
            plateImages = Enum.GetValues<PhoenixPlate>()
                .ToDictionary(p => p.GetName(), p => ShareCardImages.Plate(p)),
            floors = cutoffsOf.ToDictionary(
                m => m.ToString(),
                m => PhoenixLetterGradeHelperMethods.LadderFor(m).Reverse()
                    .Select(g => new { grade = g.GetName(), floor = (int)g.GetMinimumScoreFor(m) })
                    .ToArray()),
            calorieThresholds = ScoreScreen.EstimatedNoteCountThresholds
                .OrderBy(kv => kv.Key)
                .Select(kv => new[] { kv.Key, kv.Value })
                .ToArray()
        });
    }
}
