using System.Globalization;
using Microsoft.Extensions.Localization;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.Components;

namespace ScoreTracker.Web.Services;

public static class CommentOffers
{
    public static IReadOnlyList<CommentReportReason> Reasons { get; } = new[]
    {
        CommentReportReason.SpamOrAdvertising,
        CommentReportReason.OffTopic,
        CommentReportReason.WrongInformation,
        CommentReportReason.HateOrDiscrimination,
        CommentReportReason.ThreatsOrHarassment,
        CommentReportReason.JustWantAttention
    };

    public static CommentRights To(CommentRecord comment, bool isNote, bool isReply, bool isSignedIn, bool mayPost)
    {
        if (comment.Deletion != null) return CommentRights.None;

        var isOwn = isNote || comment.ViewerIsAuthor;
        var rights = CommentRights.None;
        if (isSignedIn && !isOwn) rights |= CommentRights.Like | CommentRights.Report;
        if (isSignedIn && mayPost && !isNote && !isReply) rights |= CommentRights.Answer;
        if (isOwn) rights |= CommentRights.Delete;
        if (isOwn && mayPost) rights |= CommentRights.Edit;
        if (comment.ViewerMayModerate && !isNote) rights |= CommentRights.Remove;
        return rights;
    }

    public static string NameOf(CommentReportReason reason, IStringLocalizer L)
    {
        return reason switch
        {
            CommentReportReason.SpamOrAdvertising => L["Spam or advertising"],
            CommentReportReason.OffTopic => L["Off topic"],
            CommentReportReason.WrongInformation => L["Wrong information"],
            CommentReportReason.HateOrDiscrimination => L["Hate or discrimination"],
            CommentReportReason.JustWantAttention => L["I just want attention. Hi."],
            _ => L["Threats or harassment"]
        };
    }

    public static string NameOf(CommentScopeRecord scope, IStringLocalizer L)
    {
        return scope.Audience switch
        {
            { IsPublic: true } => L["Public"],
            { IsPrivate: true } => L["Chart Details: Notes"],
            _ => scope.Label
        };
    }

    public static string LanguageOf(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return string.Empty;
        try
        {
            return CultureInfo.GetCultureInfo(tag).NativeName;
        }
        catch (CultureNotFoundException)
        {
            return tag;
        }
    }

    public static string LanguageToReadIn(string locale)
    {
        try
        {
            return CultureInfo.GetCultureInfo(locale.Split('-')[0]).NativeName;
        }
        catch (CultureNotFoundException)
        {
            return locale;
        }
    }
}
