using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Domain.Pql;

[ExcludeFromCodeCoverage]
internal sealed record PqlChart(Chart Chart, IReadOnlyList<string> Skills, decimal? Nps,
    TierListCategory? PassDifficulty, TierListCategory? ScoreDifficulty, double? ScoringLevel);

[ExcludeFromCodeCoverage]
internal sealed record PqlBest(bool Passed, string? Grade, int? Score, PhoenixPlate? Plate, int DaysAgo);

[ExcludeFromCodeCoverage]
internal sealed record PqlPlayer(IReadOnlyDictionary<Guid, PqlBest> Bests, IReadOnlySet<Guid> ToDo,
    IReadOnlySet<Guid> Favorites, IReadOnlySet<Guid> Pumbility)
{
    public static readonly PqlPlayer Nobody = new(new Dictionary<Guid, PqlBest>(), new HashSet<Guid>(),
        new HashSet<Guid>(), new HashSet<Guid>());
}

internal readonly record struct PqlRow(PqlChart Facts, PqlPlayer Player)
{
    public Chart Chart => Facts.Chart;

    public Song Song => Facts.Chart.Song;

    public PqlBest? Best => Player.Bests.GetValueOrDefault(Facts.Chart.Id);

    public PqlBest? Pass => Best is { Passed: true } best ? best : null;
}
