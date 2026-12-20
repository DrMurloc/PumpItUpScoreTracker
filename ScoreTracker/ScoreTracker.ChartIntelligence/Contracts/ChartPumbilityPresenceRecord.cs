using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartIntelligence.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartPumbilityPresenceRecord(
    IReadOnlyList<PumbilityPresenceColumn> Columns,
    int? MostHeld,
    IReadOnlyList<PumbilityPresenceRun> Ratings,
    PumbilityPresenceViewer? Viewer,
    DateTimeOffset ComputedAt,
    PumbilityPresenceCrowding? Crowding = null);

[ExcludeFromCodeCoverage]
public sealed record PumbilityPresenceCrowding(int LowestScore);

[ExcludeFromCodeCoverage]
public sealed record PumbilityPresenceColumn(
    Name Band,
    Name Gem,
    int? Level,
    int Players,
    int Holders,
    PumbilitySpots? Spots,
    IReadOnlyList<double> Dots,
    PumbilitySpotBox? Folder,
    PumbilityPresenceRating? Rating,
    bool Undercounted = false)
{
    public double Share => Players == 0 ? 0 : (double)Holders / Players;

    public bool IsThin => Players < PumbilityBand.MinimumForLevel;
}

[ExcludeFromCodeCoverage]
public sealed record PumbilitySpots(double Min, double P25, double Median, double P75, double Max);

[ExcludeFromCodeCoverage]
public sealed record PumbilitySpotBox(double P25, double Median, double P75);

public enum PumbilityPresenceRating
{
    Higher,
    Same,
    Lower
}

[ExcludeFromCodeCoverage]
public sealed record PumbilityPresenceRun(PumbilityPresenceRating Rating, IReadOnlyList<Name> Gems);

[ExcludeFromCodeCoverage]
public sealed record PumbilityPresenceViewer(int Column, double? Spot);
