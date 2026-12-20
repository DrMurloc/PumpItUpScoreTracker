using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services;

public static class PeerStandingText
{
    public static string? Standing(PeerStanding? standing, bool isPerfectGame, IStringLocalizer<App> l)
    {
        if (standing is not { HasCohort: true }) return null;

        if (isPerfectGame && standing.PerfectGames > 0)
            return l["PG · {0} of {1} peers have it", standing.PerfectGames, standing.Passed].Value;

        return l["#{0} of {1} peers", standing.Place, standing.Cohort].Value;
    }

    public static string Summary(PeerStanding standing, IStringLocalizer<App> l)
    {
        var beat = l["You beat {0}%", Math.Round((standing.Percentile ?? 0) * 100)].Value;
        return $"{beat} · {NotPassed(standing, l)}";
    }

    public static MarkupString ToNextGrade(GradeProgress progress, IStringLocalizer<App> l)
    {
        var points = $"<b>{WebUtility.HtmlEncode(progress.PointsToNext.ToString("N0"))}</b>";
        return (MarkupString)(progress.NextGrade is { } next
            ? l["{0} to {1} (next grade)", points, WebUtility.HtmlEncode(next.GetName())].Value
            : l["{0} to a Perfect Game", points].Value);
    }

    public static string ThroughGrade(GradeProgress progress, IStringLocalizer<App> l) =>
        l["{0}% of the way through {1}", progress.PointsIntoGrade * 100 / progress.GradeWidth,
            progress.Grade.GetName()].Value;

    public static string NotPassed(PeerStanding standing, IStringLocalizer<App> l)
    {
        if (standing.NotPassed == 0) return l["Every peer has passed it"].Value;
        var line = standing.NotPassed == 1
            ? l["One more hasn't passed it"].Value
            : l["{0} more haven't passed it", standing.NotPassed].Value;
        return standing.Broke > 0 ? $"{line} ({l["{0} broke", standing.Broke].Value})" : line;
    }
}
