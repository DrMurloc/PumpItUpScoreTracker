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

    public static string? NobodyDoesItMore(this IStringLocalizer<App> L, PlayerType2026 type)
    {
        return type switch
        {
            PlayerType2026.PumpMashter => (string)L["Nobody mashes harder than you."],
            PlayerType2026.Regular => L["Nobody shows up more than you."],
            PlayerType2026.Trendsetter => L["Nobody is quicker to a new song than you."],
            PlayerType2026.PartyPlayer => L["Nobody dances with more people than you."],
            PlayerType2026.Collector => L["Nobody collects harder than you."],
            PlayerType2026.Grinder => L["Nobody tries again more than you."],
            PlayerType2026.Perfectionist => L["Nobody is pickier than you."],
            PlayerType2026.Hipster => L["Nobody skips the hits more than you."],
            PlayerType2026.Explorer => L["Nobody wanders further than you."],
            PlayerType2026.CoolHead => L["Nobody keeps a cooler head than you."],
            PlayerType2026.QuickStop => L["Nobody is out the door faster than you."],
            PlayerType2026.Marathoner => L["Nobody stays later than you."],
            PlayerType2026.Loyalist => L["Nobody is more loyal than you."],
            _ => null
        };
    }

    public static Sentence HowMany(this IStringLocalizer<App> L, PlayerType2026? type, int players, bool startsASentence = false)
    {
        return new Sentence(type switch
        {
            PlayerType2026.Regular => players == 1 ? L["{0} Regular"] : L["{0} Regulars"],
            PlayerType2026.PartyPlayer => players == 1 ? L["{0} Party Player"] : L["{0} Party Players"],
            PlayerType2026.PumpMashter => players == 1 ? L["{0} Pump Mashter"] : L["{0} Pump Mashters"],
            PlayerType2026.WildCard => players == 1 ? L["{0} Wild Card"] : L["{0} Wild Cards"],
            PlayerType2026.Collector => players == 1 ? L["{0} Collector"] : L["{0} Collectors"],
            PlayerType2026.Trendsetter => players == 1 ? L["{0} Trendsetter"] : L["{0} Trendsetters"],
            PlayerType2026.Hipster => players == 1 ? L["{0} Hipster"] : L["{0} Hipsters"],
            PlayerType2026.Specialist => players == 1 ? L["{0} Specialist"] : L["{0} Specialists"],
            PlayerType2026.Perfectionist => players == 1 ? L["{0} Perfectionist"] : L["{0} Perfectionists"],
            PlayerType2026.Grinder => players == 1 ? L["{0} Grinder"] : L["{0} Grinders"],
            PlayerType2026.CoolHead => players == 1 ? L["{0} Cool Head"] : L["{0} Cool Heads"],
            PlayerType2026.QuickStop => players == 1 ? L["{0} Quick Stop"] : L["{0} Quick Stops"],
            PlayerType2026.Explorer => players == 1 ? L["{0} Explorer"] : L["{0} Explorers"],
            PlayerType2026.PassPusher => players == 1 ? L["{0} Pass Pusher"] : L["{0} Pass Pushers"],
            PlayerType2026.Marathoner => players == 1 ? L["{0} Marathoner"] : L["{0} Marathoners"],
            PlayerType2026.Loyalist => players == 1 ? L["{0} Loyalist"] : L["{0} Loyalists"],
            _ => L["{0} too early to call"]
        }, startsASentence ? SaidValue.Few(players) : players);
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
