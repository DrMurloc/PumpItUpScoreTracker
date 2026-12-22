using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.OfficialMirror.Domain;

internal sealed record RatingBoardEntry(string BoardName, string Username, decimal Value, Uri? AvatarUrl = null);

internal sealed record MissingChartSighting(string SongName, string ChartType, int? Level);

internal sealed record OfficialChartBoardResult(int BoardIndex, int BoardsTotal, Chart? Chart,
    string? SkipReason, IReadOnlyList<OfficialChartLeaderboardEntry> Entries,
    MissingChartSighting? Missing = null);

internal sealed record MissingChartRow(int Id, string SongName, string ChartType, int? Level,
    DateTimeOffset FirstIdentified, DateTimeOffset LastIdentified);
