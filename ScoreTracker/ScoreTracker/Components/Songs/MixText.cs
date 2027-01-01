using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.Songs;

public sealed class MixText(IStringLocalizer<App> L, MixPage page)
{
    private const int TheFirstOnes = 6;

    public string Title => page.Charts == 0 ? page.Mix.GetName() : L["{0} song list, and what changed", page.Mix.GetName()];

    public string Description
    {
        get
        {
            if (page.Charts == 0) return NobodyKnowsItsSongs(L);
            var (songs, charts, fresh) = (page.Songs.ToString("N0"), page.Charts.ToString("N0"), page.NewSongs.ToString("N0"));
            return (Before, page.CameOutOn, page.NewSongs) switch
            {
                ({ } before, { } day, 0) => L["{0} songs and {1} charts, since {2}. It brought no new song, and what was uprated, downrated, added and taken out since {3}.", songs, charts, VersionStampText.Day(day), before.GetName()],
                ({ } before, { } day, > 1) => L["{0} songs and {1} charts, since {2}. {3} songs were new, and what was uprated, downrated, added and taken out since {4}.", songs, charts, VersionStampText.Day(day), fresh, before.GetName()],
                _ => SongText.OneAfterTheOther(page.CameOutOn is { } since ? L["{0} songs and {1} charts, since {2}.", songs, charts, VersionStampText.Day(since)] : $"{HowMuch(page.Songs, page.Charts, L)}.",
                    page.NewSongs switch { 0 => L["It brought no new song."], 1 => L["{0} song was new.", 1], _ => L["{0} songs were new.", fresh] })
            };
        }
    }

    public string Sentence => SongText.OneAfterTheOther(HowManyHaveMore, page.Mix.HasTheOldScale() ? L["Its levels are on the scale from before 2004."] : null);

    private MixEnum? Before => page.Mix.IsBesideTheMainLine() ? null : page.Mix.GetMixBefore();

    private string? HowManyHaveMore => page.MixesWithMoreCharts switch
    {
        0 => L["No mix has more charts."],
        1 => L["Only {0} mix has more charts.", 1],
        < TheFirstOnes => L["Only {0} mixes have more charts.", page.MixesWithMoreCharts],
        _ => null
    };

    public static string TitleOfTheList(IStringLocalizer<App> L)
    {
        return L["Mixes since 1999"];
    }

    public static string DescriptionOfTheList(IStringLocalizer<App> L)
    {
        return L["{0} mixes in order, with the songs each one brought, kept and dropped.", Enum.GetValues<MixEnum>().Length];
    }

    public static string NobodyKnowsItsSongs(IStringLocalizer<App> L)
    {
        return $"{L["Its songs aren’t known yet"]}.";
    }

    public static string HowMuch(int songs, int charts, IStringLocalizer<App> L)
    {
        return songs > 1 ? L["{0} songs, {1} charts", songs.ToString("N0"), charts.ToString("N0")]
            : charts == 1 ? L["{0} song, {1} chart", songs, charts]
            : L["{0} song, {1} charts", songs, charts.ToString("N0")];
    }

    public static string LevelsOf(SongWithCharts song, IStringLocalizer<App> L)
    {
        if (song.Charts[0].Mix.HasTheOldScale()) return song.Charts.Count.ToString("N0");
        var usual = song.Charts.Where(chart => chart.Type is ChartType.Single or ChartType.Double).ToArray();
        return string.Join(" ", (usual.Length > 0 ? usual : song.Charts).GroupBy(chart => chart.Type).Select(type =>
            type.Key == ChartType.CoOp ? L["Recap: Co-op"].Value : Span(type.Key.GetShortHand(), (int)type.First().Level, (int)type.Last().Level)));
    }

    public static string NameOf(VersionStamp update)
    {
        return VersionStampText.Patch(update) ?? update.Version;
    }

    private static string Span(string type, int lowest, int highest)
    {
        return lowest == highest ? $"{type}{lowest}" : $"{type}{lowest}–{highest}";
    }
}

public sealed class UpdateText(IStringLocalizer<App> L, UpdatePage page)
{
    private const int MostNames = 5;

    public string Title => page.Songs == 1
        ? $"{page.Name.Mix.GetName()} {MixText.NameOf(page.Name)}: {MixText.HowMuch(page.Songs, page.Charts, L)}"
        : L["{0} {1}: {2} songs, {3} charts", page.Name.Mix.GetName(), MixText.NameOf(page.Name), page.Songs.ToString("N0"), page.Charts.ToString("N0")];

    public string Description => SongText.OneAfterTheOther(
        page.Name.ReleaseDate is { } day ? $"{VersionStampText.Day(day)}." : null,
        page.NewSongs.Count > 0 ? L["New songs: {0}.", string.Join(", ", page.NewSongs.Take(MostNames).Select(song => song.Song.Name))] : null,
        page.Hardest is { } hardest ? L["The hardest is {0}.", $"{hardest.Song.Name} {hardest.DifficultyDisplay}"] : null);

    public string WhatItBrought => SongText.OneAfterTheOther(
        page.NewSongs.Count switch { 0 => L["No new song."], 1 => L["{0} new song.", 1], _ => L["{0} new songs.", page.NewSongs.Count.ToString("N0")] },
        page.OlderSongs.Count switch { 0 => null, 1 => L["New charts for {0} older song.", 1], _ => L["New charts for {0} older songs.", page.OlderSongs.Count.ToString("N0")] });
}
