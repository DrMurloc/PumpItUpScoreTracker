using System.Diagnostics.CodeAnalysis;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

[ExcludeFromCodeCoverage]
public sealed record SessionBreakdown(
    RecentSessionsPage.SessionGroup Group,
    IReadOnlyList<ScoreSessionRecord> Sessions,
    IReadOnlyDictionary<Guid, Chart> Charts,
    IReadOnlyList<SessionScore> Scores,
    SessionCeremony Ceremony,
    IReadOnlyList<PlayerMilestoneRecord> Milestones,
    IReadOnlyList<SessionTitleBarModel> TitleBars,
    bool CaptureWindowOpen = false,
    int CapturedRows = 0,
    IReadOnlyList<HardmodeTitleBar>? HardmodeBars = null)
{
    public bool CapturePending => CaptureWindowOpen && CapturedRows == 0;
    public string? AccountTag => SessionCards.Tags(Sessions);

    public int PassCount => Group.Rows.Count(r => r.Classification == ScoreEventClassification.NewPass);
    public int UpscoreCount => Group.Rows.Count(r => r.Classification == ScoreEventClassification.Upscore);

    public int PlayCount => Group.Rows.Count;
}

public static class SessionCards
{
    public static string? Tags(IEnumerable<ScoreSessionRecord> sessions)
    {
        var tags = sessions
            .OrderBy(s => s.StartedAt)
            .Select(s => s.AccountTag)
            .OfType<string>()
            .Distinct()
            .ToArray();
        return tags.Length == 0 ? null : string.Join(", ", tags);
    }
}

[ExcludeFromCodeCoverage]
public sealed record SessionScore(
    RecentSessionsPage.ScoreEventRecord Row,
    Chart? Chart,
    HighlightFlags Flags,
    HighlightDetail? Detail,
    int? Phoenix1Gain = null,
    PeerStanding? Standing = null)
{
    public bool IsFlagged => Flags != HighlightFlags.None;

    public double? PeerPercentile => Standing?.Percentile;

    public bool IsPerfectGame => Row.Score == 1_000_000 && !Row.IsBroken;
}

[ExcludeFromCodeCoverage]
public sealed record SessionCeremony(
    double CurrentPumbility,
    double? PumbilityOld,
    double? PumbilityNew,
    double? SinglesCompetitiveOld,
    double? SinglesCompetitiveNew,
    double? DoublesCompetitiveOld,
    double? DoublesCompetitiveNew,
    double CurrentSinglesCompetitive,
    double CurrentDoublesCompetitive,
    int? OfficialRank,
    int? OfficialRankOld,
    DateTimeOffset? OfficialRankAsOf)
{
    public double? PumbilityGain => PumbilityNew - PumbilityOld;

    public double HeadlinePumbility => PumbilityNew ?? CurrentPumbility;

    public bool AnythingMoved => PumbilityNew != null || SinglesCompetitiveNew != null
                                                      || DoublesCompetitiveNew != null;
}

[ExcludeFromCodeCoverage]
public sealed record SessionTitleBarModel(
    string Scope,
    string Title,
    double OldPercent,
    double NewPercent,
    int Current,
    int Required);

[ExcludeFromCodeCoverage]
public sealed record SessionHistoryRow(
    Guid? SessionId,
    DateOnly? Day,
    MixEnum Mix,
    string Source,
    DateTimeOffset Start,
    DateTimeOffset End,
    int Passes,
    int Upscores,
    int Plays,
    IReadOnlyList<Chart> TopCharts,
    int MoreCharts,
    string LevelSpan,
    IReadOnlyList<PlayerMilestoneRecord> Headline,
    string? AccountTag)
{
    public TimeSpan Duration => End - Start;
}
