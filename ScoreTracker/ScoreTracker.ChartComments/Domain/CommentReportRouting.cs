using ScoreTracker.ChartComments.Contracts;

namespace ScoreTracker.ChartComments.Domain;

internal static class CommentReportRouting
{
    public static bool EscalatesToSite(CommentReportReason reason) =>
        reason is CommentReportReason.HateOrDiscrimination or CommentReportReason.ThreatsOrHarassment;

    public static bool IsSiteOnly(CommentReportReason reason) =>
        reason is CommentReportReason.JustWantAttention;

    public static bool ReachesCommunity(CommentReportReason reason) => !IsSiteOnly(reason);

    public static bool ReachesSiteFromCommunity(CommentReportReason reason) =>
        EscalatesToSite(reason) || IsSiteOnly(reason);
}
