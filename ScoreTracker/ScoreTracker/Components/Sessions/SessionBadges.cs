using Microsoft.Extensions.Localization;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Web.Components;

internal static class SessionBadges
{
    internal sealed record SessionBadge(string Text, string Tooltip, string Class = "sbd-badge");

    private const int PerfectGame = 1_000_000;

    private const double MinimumCompetitiveGain = 0.05;

    internal static IEnumerable<SessionBadge> For(SessionScore score, IStringLocalizer<App> l,
        bool includeGain, bool includePhoenix1 = true)
    {
        var detail = score.Detail;
        if (score.Flags.HasFlag(HighlightFlags.PumbilityTop50))
            yield return new SessionBadge(detail?.PumbilityRank is { } r ? $"👑 #{r}" : "👑",
                l["In your PUMBILITY top 50"].Value);
        if (includeGain && detail?.PumbilityGain is { } gain && gain > 0)
            yield return new SessionBadge($"+{PumbilityFormat.Gain(gain)}",
                l["What this play added to your PUMBILITY"].Value, "sbd-gain");
        if (score.Flags.HasFlag(HighlightFlags.HardmodeTop50))
            yield return new SessionBadge(detail?.HardmodeRank is { } hard ? $"💀 #{hard}" : "💀",
                l["In your Hardmode fifty"].Value, "sbd-badge hmd-badge");
        if (includeGain && detail?.HardmodeGain is { } hardGain && hardGain > 0)
            yield return new SessionBadge($"+{PumbilityFormat.Gain(hardGain)}",
                l["What this play added to your Hardmode pool"].Value, "hmd-gain");
        if (score.Flags.HasFlag(HighlightFlags.FolderCompletion90))
            yield return new SessionBadge("📁", l["Nearly complete folder"].Value);
        if (CompetitiveReadout(score) is { } readout)
            yield return new SessionBadge(readout,
                l["What this score rates, against your level when the session reached it"].Value,
                "sbd-comp");
        if (score.Flags.HasFlag(HighlightFlags.FolderDebut))
            yield return new SessionBadge(detail?.FolderDebutOrdinal is { } o ? $"🆕 #{o}" : "🆕",
                l["One of your first passes in this folder"].Value);
        if (score.Flags.HasFlag(HighlightFlags.OfficialBoardPlacement) && detail?.OfficialPlace is { } place)
            yield return new SessionBadge($"🌐 ~#{place}", l["Estimated place on the official board"].Value);
        if (detail?.AttemptsBeforeClear is { } attempts && attempts > 0)
            yield return new SessionBadge($"🎯 {attempts + 1}", l["Attempts before this clear"].Value);
        if (score.Row.IsReclear)
            yield return new SessionBadge("🔁", l["Passed in other mixes"].Value);
        if (includePhoenix1 && score.Phoenix1Gain is { } phoenix1)
            yield return new SessionBadge(l["+{0} over P1", phoenix1.ToString("N0")].Value,
                l["The first Phoenix 2 score to beat your Phoenix 1 best"].Value, "sbd-p1");
    }

    internal static string? Standing(SessionScore score, IStringLocalizer<App> l)
    {
        if (score.Row.IsBroken) return null;
        return PeerStandingText.Standing(score.Standing, score.IsPerfectGame, l);
    }

    private static string? CompetitiveReadout(SessionScore score)
    {
        if (score.Detail?.CompetitiveBaseline is not { } baseline) return null;
        if (score.Chart is not { } chart || score.Row.Score is not { } value || score.Row.IsBroken) return null;
        if (chart.Type == ChartType.CoOp) return null;

        var rated = ScoringConfiguration.CalculateFungScore(chart.Level, PhoenixScore.From(value), chart.Type);
        var over = rated - baseline;
        return over < MinimumCompetitiveGain
            ? null
            : $"{rated:N1} (+{over:N1})";
    }
}
