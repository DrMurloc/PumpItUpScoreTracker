using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Words;

public static class TypeWords
{
    public static string NameOf(this IStringLocalizer<App> L, PlayerType2026 type)
    {
        return type switch
        {
            PlayerType2026.Regular => L["Regular"],
            PlayerType2026.PartyPlayer => L["Party Player"],
            PlayerType2026.PumpMashter => L["Pump Mashter"],
            PlayerType2026.WildCard => L["Wild Card"],
            PlayerType2026.Collector => L["Collector"],
            PlayerType2026.Trendsetter => L["Trendsetter"],
            PlayerType2026.Hipster => L["Hipster"],
            PlayerType2026.Specialist => L["Specialist"],
            PlayerType2026.Perfectionist => L["Recap: Perfectionist"],
            PlayerType2026.Grinder => L["Grinder"],
            PlayerType2026.CoolHead => L["Cool Head"],
            PlayerType2026.QuickStop => L["Quick Stop"],
            PlayerType2026.Explorer => L["Explorer"],
            PlayerType2026.PassPusher => L["Recap: Pass Pusher"],
            PlayerType2026.Marathoner => L["Marathoner"],
            PlayerType2026.Loyalist => L["Loyalist"],
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };
    }

    public static string MeaningOf(this IStringLocalizer<App> L, PlayerType2026 type)
    {
        return type switch
        {
            PlayerType2026.Regular => L["You could set a clock by them."],
            PlayerType2026.PartyPlayer => L["Rarely plays alone."],
            PlayerType2026.PumpMashter => L["Stomps through what's too fast."],
            PlayerType2026.WildCard => L["No pattern anyone could name."],
            PlayerType2026.Collector => L["Plays what counts: titles, folders, PUMBILITY."],
            PlayerType2026.Trendsetter => L["First on every new song."],
            PlayerType2026.Hipster => L["Plays what the rest of the world skips."],
            PlayerType2026.Specialist => L["One pad or two, never both."],
            PlayerType2026.Perfectionist => L["Would rather start over than settle."],
            PlayerType2026.Grinder => L["Loses, then picks the same chart again."],
            PlayerType2026.CoolHead => L["Knows when a run is lost, and steps off."],
            PlayerType2026.QuickStop => L["In, a few songs, out."],
            PlayerType2026.Explorer => L["Always on to a chart they've never touched."],
            PlayerType2026.PassPusher => L["Takes the pass today. The grade can wait."],
            PlayerType2026.Marathoner => L["Long nights and Full Songs."],
            PlayerType2026.Loyalist => L["Keeps coming back to the same favorites."],
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };
    }

    public static IReadOnlyList<Sentence> LineOf(this IStringLocalizer<App> L, WhatTheyPlayed played)
    {
        return new[]
        {
            new Sentence(L["{0} songs by {1} artists, from level {2} to {3}."], played.Songs, played.Artists,
                played.LowestLevel, played.HighestLevel)
        };
    }

    public static IEnumerable<PlayerType2026> EveryType(this TypeSlide slide)
    {
        return slide.Players.Keys.Union(Enum.GetValues<PlayerType2026>());
    }
}
