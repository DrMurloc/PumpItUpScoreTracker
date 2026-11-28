using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartIntelligence.Domain;

internal static class ChartPresenceReading
{
    public const int SpotsApartToRate = 5;

    public const int FolderSpotsToRate = 10;

    public const int FolderSpotsToDraw = ChartPresenceCensus.HoldersForABox;

    public static ChartPumbilityPresenceRecord? Read(IReadOnlyList<ChartPresenceColumnRow> columns,
        IReadOnlyList<ChartPresenceRow> rows, DateTimeOffset computedAt, double? viewerPumbility,
        double? viewerSpot, PumbilityPresenceCrowding? crowding = null)
    {
        if (rows.Count == 0) return null;

        var countsBoardPlayers = rows[0].CountsBoardPlayers;
        var byColumn = rows.ToDictionary(r => r.Column);
        var ordered = columns.Where(c => c.CountsBoardPlayers == countsBoardPlayers).OrderBy(c => c.Order).ToArray();
        if (ordered.Length == 0) return null;
        var bands = ordered.Select(c => PumbilityBand.ByName(MixEnum.Phoenix2, PumbilityPool.Total, c.Band)).ToArray();

        var presence = ordered.Select((column, i) =>
        {
            var band = bands[i];
            var players = column.Players;
            byColumn.TryGetValue(column.Order, out var row);
            return new PumbilityPresenceColumn(column.Band, band?.Gem ?? column.Band, band?.Level, players,
                row?.Holders ?? 0, row?.Spots, row?.Dots ?? Array.Empty<double>(),
                row is { FolderSpots: >= FolderSpotsToDraw } ? row.Folder : null, Rate(players, row),
                crowding != null && players > column.SitePlayers);
        }).ToArray();

        PumbilityPresenceViewer? viewer = null;
        if (viewerPumbility is { } pumbility)
        {
            var column = Array.FindIndex(bands, band => band?.Holds(pumbility) == true);
            if (column >= 0) viewer = new PumbilityPresenceViewer(column, viewerSpot);
        }

        return new ChartPumbilityPresenceRecord(presence, MostHeld(presence), Runs(presence), viewer, computedAt,
            crowding);
    }

    private static PumbilityPresenceRating? Rate(int players, ChartPresenceRow? row)
    {
        if (row is not { Spots: { } spots, Folder: { } folder }) return null;
        if (players < PumbilityBand.MinimumForLevel || row.Holders < ChartPresenceCensus.HoldersForABox ||
            row.FolderSpots < FolderSpotsToRate)
            return null;
        if (folder.Median - spots.Median >= SpotsApartToRate) return PumbilityPresenceRating.Higher;
        return spots.Median - folder.Median >= SpotsApartToRate
            ? PumbilityPresenceRating.Lower
            : PumbilityPresenceRating.Same;
    }

    private static int? MostHeld(IReadOnlyList<PumbilityPresenceColumn> columns)
    {
        var held = columns.Select((column, i) => (column, i)).Where(c => c.column.Holders > 0).ToArray();
        if (held.Length == 0) return null;
        var candidates = held.Any(c => !c.column.IsThin) ? held.Where(c => !c.column.IsThin).ToArray() : held;
        return candidates
            .OrderByDescending(c => c.column.Share)
            .ThenByDescending(c => c.column.Players)
            .First().i;
    }

    private static IReadOnlyList<PumbilityPresenceRun> Runs(IReadOnlyList<PumbilityPresenceColumn> columns)
    {
        var runs = new List<(PumbilityPresenceRating Rating, List<Name> Gems)>();
        foreach (var gem in columns.Where(c => c.Rating != null).GroupBy(c => c.Gem))
        {
            var rating = gem.GroupBy(c => c.Rating!.Value)
                .Select(g => (Rating: g.Key, Holders: g.Sum(c => c.Holders)))
                .OrderByDescending(g => g.Holders)
                .ThenBy(g => g.Rating)
                .First().Rating;
            if (runs.Count > 0 && runs[^1].Rating == rating) runs[^1].Gems.Add(gem.Key);
            else runs.Add((rating, new List<Name> { gem.Key }));
        }

        return runs.Select(r => new PumbilityPresenceRun(r.Rating, r.Gems)).ToArray();
    }
}
