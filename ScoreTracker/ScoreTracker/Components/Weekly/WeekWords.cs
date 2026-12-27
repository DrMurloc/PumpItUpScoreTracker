using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Services;
using ScoreTracker.Web.Services.Localization;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.Web.Components.Weekly;

public static class WeekWords
{
    private const char BoldBegins = '\u0001';
    private const char NameBegins = '\u0002';
    private const char BoldEnds = '\u0003';
    private const string AfterAWord = " ,.…";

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

    public static string Over(int players, int everybody, int sinceYesterday, TodaysStep? daily, DateTimeOffset now, IStringLocalizer<App> L)
    {
        var howMany = players == everybody ? Players(players, sinceYesterday, L)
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

    public static RenderFragment? WhatHappened(BoardStory story, bool isYou, bool isFinished, IStringLocalizer<App> L)
    {
        var (who, with, points) = (NameOf(story.Player, L), NameOf(story.With, L), story.Number.ToString("N0"));
        string words = (story.Kind, isYou, isFinished) switch
        {
            (BoardStoryKind.PassedYou, _, _) => L["{0} passed you", who],
            (BoardStoryKind.IsBehindYou, _, _) => L["{0} is {1} behind you", who, points],
            (BoardStoryKind.SharesFirstPlace, true, false) => L["You share first place with {0}", with],
            (BoardStoryKind.SharesFirstPlace, true, true) => L["You shared first place with {0}", with],
            (BoardStoryKind.SharesFirstPlace, false, false) => L["{0} shares first place with {1}", who, with],
            (BoardStoryKind.SharesFirstPlace, false, true) => L["{0} shared first place with {1}", who, with],
            (BoardStoryKind.LeadsBy, true, false) => L["You lead by {0}", points],
            (BoardStoryKind.LeadsBy, true, true) => L["You won by {0}", points],
            (BoardStoryKind.LeadsBy, false, false) => L["{0} leads by {1}", who, points],
            (BoardStoryKind.LeadsBy, false, true) => L["{0} won by {1}", who, points],
            (BoardStoryKind.IsTheOnlyOne, true, false) => L["You are the only one so far"],
            (BoardStoryKind.IsTheOnlyOne, true, true) => L["You were the only one"],
            (BoardStoryKind.IsTheOnlyOne, false, false) => L["{0} is the only one so far", who],
            (BoardStoryKind.IsTheOnlyOne, false, true) => L["{0} was the only one", who],
            (_, true, _) => L["You came in #{0}", story.Number],
            _ => L["{0} came in #{1}", who, story.Number]
        };
        return InBold(isYou ? WithYouInBold(words, L) : words);
    }

    public static string DayOf(DateOnly day, DateTimeOffset now, IStringLocalizer<App> L)
    {
        return (PlayDay.Of(now).DayNumber - day.DayNumber) switch
        {
            0 => L["Today"],
            1 => L["Yesterday"],
            _ => BoardDay.NameOf(new DateTimeOffset(day.ToDateTime(new TimeOnly(5, 0)), TimeSpan.Zero))
        };
    }

    public static string? InPlaceOfThePlace(NewsKind? kind, IStringLocalizer<App> L)
    {
        return kind switch
        {
            NewsKind.PassedYou => L["Passed you"],
            NewsKind.FirstOnIt => L["First on it"],
            NewsKind.TookFirstPlace => L["Took first place"],
            _ => null
        };
    }

    public static RenderFragment? LastWeek(LastWeeksBest best, IStringLocalizer<App> L)
    {
        return InBold(L["Last week {0}", Bold(L["Weekly Charts: #{0} of {1}", best.Place, best.Of.ToString("N0")])]);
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
        return canImport ? OneAfterTheOther(signIn, L["Your scores enter by themselves when you import them."]) : signIn;
    }

    public static string WeekOfTheMonth(MonthView month, IStringLocalizer<App> L)
    {
        return L["Week {0} of the month · best {1} count", month.Weeks, month.Counts];
    }

    public static RenderFragment? WhatYoursCountFor(MonthRow yours, MonthView month, string? unit, IStringLocalizer<App> L)
    {
        var many = yours.Counted.Count;
        string worth = Worth(yours.Total, unit), sum = many == 1 ? L["Your {0} entry counts for {1}.", Bold("1"), worth] : L["Your {0} entries count for {1}.", Bold($"{many}"), worth];
        if (!month.IsRunning) return InBold(sum);
        return InBold(OneAfterTheOther(sum, month.Counts > many ? L["Room for {0} more", month.Counts - many] : L["Better ones take their place"]));
    }

    public static RenderFragment? WhoLeads(MonthRow first, string? unit, IStringLocalizer<App> L)
    {
        return InBold(L["{0} leads with {1}", NameOf(first.Player, L), Worth(first.Total, unit)]);
    }

    public static RenderFragment? WhatTheNextPlaceTakes(MonthBoard board, MonthRow yours, IStringLocalizer<App> L)
    {
        if (yours.Place == 1) return null;
        var next = board.Rows[yours.Place - 2];
        return NextPlaceInBold(new WeekStanding(yours.Place, new NextPlace(next.Place, (int)(next.Total - yours.Total) + 1)), L);
    }

    public static string? NextPlace(WeekStanding? yours, IStringLocalizer<App> L)
    {
        return Written(yours, points => points, L);
    }

    public static RenderFragment? NextPlaceInBold(WeekStanding? yours, IStringLocalizer<App> L)
    {
        return InBold(Written(yours, Bold, L));
    }

    public static string? WhereYourBestWouldBe(BestStanding? best, IStringLocalizer<App> L)
    {
        return best is { ChartSuitsYou: true } ? L["Your best would be #{0}", best.Place] : null;
    }

    public static RenderFragment? YourBestInBold(BestStanding? best, IStringLocalizer<App> L)
    {
        return best == null ? null : InBold(L["Your best, {0}, would be #{1}", Bold(((int)best.Score).ToString("N0")), best.Place]);
    }

    public static string PlayersBefore(int many, IStringLocalizer<App> L)
    {
        return many == 1 ? L["1 player has a score on it from another week."] : L["{0} players have a score on it from another week.", many.ToString("N0")];
    }

    private static string Players(int many, int sinceYesterday, IStringLocalizer<App> L)
    {
        if (sinceYesterday == 0) return Players(many, L);
        if (many == 1) return L["1 player, since yesterday"];
        return many == sinceYesterday ? L["{0} players, all since yesterday", many.ToString("N0")] : L["{0} players, {1} since yesterday", many.ToString("N0"), sinceYesterday.ToString("N0")];
    }

    private static string NameOf(User? player, IStringLocalizer<App> L) => $"{NameBegins}{player?.Name.ToString() ?? L["Someone who left"]}{BoldEnds}";

    private static string Worth(double total, string? unit) => unit == null ? Bold(total.ToString("N0")) : $"{Bold(total.ToString("N0"))} {unit}";

    private static string OneAfterTheOther(string first, string second)
    {
        return string.Join(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? "" : " ", first, second);
    }

    private static string Bold(string words) => $"{BoldBegins}{words}{BoldEnds}";

    private static string WithYouInBold(string words, IStringLocalizer<App> L)
    {
        string you = L["You"];
        var isWritten = words.StartsWith(you, StringComparison.Ordinal) && (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName is "ja" or "ko" || AfterAWord.Contains(words.ElementAtOrDefault(you.Length)));
        return isWritten ? Bold(you) + words[you.Length..] : words;
    }

    private static RenderFragment? InBold(string? words)
    {
        if (words == null) return null;
        return builder =>
        {
            foreach (var part in words.Split(BoldEnds))
            {
                if (part.IndexOfAny([BoldBegins, NameBegins]) is var at && at < 0)
                {
                    builder.AddContent(0, part);
                    continue;
                }

                builder.AddContent(1, part[..at]);
                builder.OpenElement(2, "b");
                if (part[at] == NameBegins) builder.AddAttribute(3, "translate", "no");
                builder.AddContent(4, part[(at + 1)..]);
                builder.CloseElement();
            }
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
