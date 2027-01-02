using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Domain.Pql;

[ExcludeFromCodeCoverage]
internal sealed record PqlChart(Chart Chart, IReadOnlyList<Chart> Life, IReadOnlyList<string> Skills, decimal? Nps,
    TierListCategory? PassDifficulty, TierListCategory? ScoreDifficulty, double? ScoringLevel)
{
    public int? LevelChanges => PqlLife.LevelChangesIn(Life);
}

[ExcludeFromCodeCoverage]
internal sealed record PqlBest(bool Passed, string? Grade, int? Score, PhoenixPlate? Plate, int DaysAgo);

[ExcludeFromCodeCoverage]
internal sealed record PqlPlayer(IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, PqlBest>> Bests,
    IReadOnlyDictionary<Guid, IReadOnlyList<string>> PassedOn, IReadOnlySet<Guid> ToDo, IReadOnlySet<Guid> Favorites,
    IReadOnlyDictionary<MixEnum, IReadOnlySet<Guid>> Pumbility)
{
    public static readonly PqlPlayer Nobody = new(new Dictionary<MixEnum, IReadOnlyDictionary<Guid, PqlBest>>(),
        new Dictionary<Guid, IReadOnlyList<string>>(), new HashSet<Guid>(), new HashSet<Guid>(),
        new Dictionary<MixEnum, IReadOnlySet<Guid>>());

    public PqlBest? BestOn(Chart chart)
    {
        return Bests.GetValueOrDefault(chart.Mix)?.GetValueOrDefault(chart.Id);
    }

    public bool HasInPumbility(Chart chart)
    {
        return Pumbility.GetValueOrDefault(chart.Mix)?.Contains(chart.Id) == true;
    }

    public PlayersCharts TheirsAmong(IReadOnlyCollection<Chart> charts)
    {
        return new PlayersCharts(ToDo, Those(HasInPumbility), Those(chart => BestOn(chart) is { Passed: true }), PassedOn.Keys.ToHashSet(),
            Those(chart => BestOn(chart) != null));

        IReadOnlySet<Guid> Those(Func<Chart, bool> are)
        {
            return charts.Where(are).Select(chart => chart.Id).ToHashSet();
        }
    }
}

internal readonly record struct PqlRow(PqlChart Facts, PqlPlayer Player)
{
    public Chart Chart => Facts.Chart;

    public Song Song => Facts.Chart.Song;

    public PqlBest? Best => Player.BestOn(Chart);

    public PqlBest? Pass => Best is { Passed: true } best ? best : null;

    public bool CountsInPumbility => Player.HasInPumbility(Chart);
}

internal static class PqlLife
{
    public const string Uprated = "Uprated";
    public const string Downrated = "Downrated";
    public const string Back = "Back";

    public static int? LevelChangesIn(IEnumerable<Chart> life)
    {
        var levels = life.Where(on => !on.Mix.IsBesideTheMainLine() && !on.Mix.HasTheOldScale()).Select(on => (int)on.Level).ToArray();
        return levels.Length == 0 ? null : levels.Skip(1).Where((level, before) => level != levels[before]).Count();
    }

    public static PqlLevel? LevelOf(Chart chart)
    {
        if (!chart.Mix.HasTheOldScale()) return ByNumber(chart);
        return chart.Slot is { } name ? new PqlLevel(PqlSides.Of(name), chart.Level) : null;
    }

    public static PqlLevel ByNumber(Chart chart)
    {
        var side = chart.Type.Category();
        return new PqlLevel(PqlSides.Of(side), side == ChartTypeCategory.CoOp ? chart.PlayerCount : (int)chart.Level);
    }

    public static IReadOnlyList<string>? ChangesOf(PqlChart facts)
    {
        var chart = facts.Chart;
        var was = facts.Life.LastOrDefault(other =>
            !other.Mix.IsBesideTheMainLine() && other.Mix.DisplayOrder() < chart.Mix.DisplayOrder());
        if (was == null) return null;
        var changes = new List<string>();
        if (chart.Type != ChartType.CoOp && AreOnOneScale(was, chart) && was.Level != chart.Level)
            changes.Add(chart.Level > was.Level ? Uprated : Downrated);
        if (!chart.Mix.IsBesideTheMainLine() && was.Mix != chart.Mix.GetMixBefore()) changes.Add(Back);
        return changes.Count == 0 ? null : changes;
    }

    private static bool AreOnOneScale(Chart was, Chart now)
    {
        return was.Mix.HasTheOldScale() == now.Mix.HasTheOldScale() && was.Slot == now.Slot;
    }
}
