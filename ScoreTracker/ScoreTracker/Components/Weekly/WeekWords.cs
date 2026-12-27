using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Services;
using ScoreTracker.Web.Services.Localization;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.Web.Components.Weekly;

public static class WeekWords
{
    private const string Here = "\u0001";

    public static string? Left(DateTimeOffset? endsAt, DateTimeOffset now, IStringLocalizer<App> L)
    {
        if (endsAt - now is not { } left || left <= TimeSpan.Zero) return null;
        return L["Weekly Charts: {0} left", left.TotalDays >= 1 ? L["Days Hours Left", (int)left.TotalDays, left.Hours]
            : left.TotalHours >= 1 ? L["Hours Minutes Left", left.Hours, left.Minutes]
            : L["Weekly Charts: {0}m", Math.Max(1, left.Minutes)]];
    }

    public static string ThisWeek(DateTimeOffset? endsAt, DateTimeOffset now)
    {
        return endsAt is { } end ? WeekOf(end) : ShortDate.Of(PlayWeek.Of(PlayDay.Of(now)));
    }

    public static string WeekOf(DateTimeOffset end)
    {
        return ShortDate.Of(PlayWeek.OfTheBoardThatEnds(end));
    }

    public static string OverAllCharts(DateTimeOffset? finishedOn, IStringLocalizer<App> L)
    {
        return finishedOn is { } date ? L["Leaderboards: Week of {0}", WeekOf(date)] : L["New charts Monday, midnight ET"];
    }

    public static string Over(int players, int everybody, TodaysStep? daily, DateTimeOffset now, IStringLocalizer<App> L)
    {
        var howMany = players == everybody ? Players(players, L)
            : everybody == 1 ? L["{0} of 1 player", players]
            : L["{0} of {1} players", players.ToString("N0"), everybody.ToString("N0")];
        if (daily == null) return howMany;
        string name = daily.IsLimbo ? L["Limbo Day, lowest pass wins"] : L["Daily Step"];
        return string.Join(" · ", new[] { name, howMany, Left(daily.EndsAt, now, L) }.OfType<string>());
    }

    public static string Everybody(int players, IStringLocalizer<App> L)
    {
        return players == 1 ? L["Everyone: 1 player"] : L["Everyone: {0} players", players.ToString("N0")];
    }

    public static string Players(int many, IStringLocalizer<App> L)
    {
        return many switch
        {
            0 => L["Weekly Charts: Nobody yet"],
            1 => L["Leaderboards: 1 player"],
            _ => L["Leaderboards: {0} players", many.ToString("N0")]
        };
    }

    public static string Charts(int many, IStringLocalizer<App> L)
    {
        return many == 1 ? L["1 chart"] : L["{0} charts", many];
    }

    public static string ChartsOf(string group, int many, IStringLocalizer<App> L)
    {
        return many == 1 ? L["{0}, 1 chart", group] : L["{0}, {1} charts", group, many];
    }

    public static string Invitation(bool canImport, IStringLocalizer<App> L)
    {
        string signIn = L["Sign in, and your place shows on every board."];
        if (!canImport) return signIn;
        return string.Join(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? "" : " ", signIn, L["Your scores enter by themselves when you import them."]);
    }

    public static string? NextPlace(WeekStanding? yours, IStringLocalizer<App> L)
    {
        return Written(yours, points => points, L);
    }

    public static RenderFragment? NextPlaceInBold(WeekStanding? yours, IStringLocalizer<App> L)
    {
        return InBold(points => Written(yours, points, L));
    }

    public static string? WhereYourBestWouldBe(BestStanding? best, IStringLocalizer<App> L)
    {
        return best is { ChartSuitsYou: true } ? L["Your best would be #{0}", best.Place] : null;
    }

    public static RenderFragment? YourBestInBold(BestStanding? best, IStringLocalizer<App> L)
    {
        return best == null ? null : InBold(points => L["Your best, {0}, would be #{1}", points(((int)best.Score).ToString("N0")), best.Place]);
    }

    public static string PlayersBefore(int many, IStringLocalizer<App> L)
    {
        return many == 1 ? L["1 player has a score on it from another week."] : L["{0} players have a score on it from another week.", many.ToString("N0")];
    }

    private static RenderFragment? InBold(Func<Func<string, string>, string?> write)
    {
        var points = "";
        var words = write(written =>
        {
            points = written;
            return Here;
        });
        if (words?.Split(Here) is not [var before, var after]) return null;
        return builder =>
        {
            builder.AddContent(0, before);
            builder.OpenElement(1, "b");
            builder.AddContent(2, points);
            builder.CloseElement();
            builder.AddContent(3, after);
        };
    }

    private static string? Written(WeekStanding? yours, Func<string, string> points, IStringLocalizer<App> L)
    {
        return yours switch
        {
            { Next: { } next } => L["{0} to #{1}", points(next.Points.ToString("N0")), next.Place],
            { FirstBy: { } by } => L["First by {0}", points(by.ToString("N0"))],
            _ => null
        };
    }
}
