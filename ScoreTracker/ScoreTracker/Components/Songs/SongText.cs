using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.Songs;

public sealed class SongText(IStringLocalizer<App> L, KnownMixes known, SongPage page, MixEnum mix)
{
    public bool IsOnTheMix => page.Mixes.Contains(mix);

    public ChartOfASong? OnlyChart => page.Charts is [var only] ? only : null;

    public string Title
    {
        get
        {
            var song = SongFacts.CreditOf(page.Song) is { } artist ? L["{0} by {1}", page.Song.Name, artist].Value : page.Song.Name.ToString();
            return $"{song}: {string.Join(", ", new[] { HowManyCharts, Speed }.OfType<string>())}";
        }
    }

    public string Description
    {
        get
        {
            var mixes = page.Mixes.Count == 1 ? L["{0} mix since {1}", 1, YearOf(page.Mixes[0])] : L["{0} mixes since {1}", page.Mixes.Count, YearOf(page.Mixes[0])];
            var facts = new[] { Speed, SongFacts.LengthOf(page.Song), HowManyCharts }.OfType<string>().Concat(Levels).Append(mixes);
            return OneAfterTheOther($"{string.Join(", ", facts)}.", WhatIsRare, WhereItStands);
        }
    }

    public string? WhatIsRare => page.Rarity is { } rare ? InWords(rare) : null;

    public string? WhereItStands
    {
        get
        {
            var here = page.Charts.Count(chart => chart.Life.Any(on => on.Mix == mix));
            if (here == page.Charts.Count) return OnlyChart != null ? L["It’s on {0}.", mix.GetName()] : L["All {0} charts are on {1}.", here, mix.GetName()];
            if (here > 0) return L["{0} has {1} of its {2} charts.", mix.GetName(), here, page.Charts.Count];
            return page.Mixes.Count == 1 ? null : L["Last on {0}, in {1}.", page.Mixes[^1].GetName(), YearOf(page.Mixes[^1])];
        }
    }

    public static string TitleOf(IReadOnlyList<SongInShort> songsOfOneName, IStringLocalizer<App> L)
    {
        var name = songsOfOneName[0].Song.Name;
        return songsOfOneName.Count == 2 ? L["{0}, two songs", name] : L["{0}: {1}", name, L["Charts: {0} songs", songsOfOneName.Count]];
    }

    public static string DescriptionOf(IReadOnlyList<SongInShort> songsOfOneName, IStringLocalizer<App> L)
    {
        var each = songsOfOneName.Select(song => (Artist: SongFacts.CreditOf(song.Song) ?? L["Artist unknown"], First: song.Mixes[0].GetName(), Last: song.Mixes[^1].GetName()))
            .Select(song => song.First == song.Last ? L["one by {0}, on {1}", song.Artist, song.First].Value : L["one by {0}, on {1} to {2}", song.Artist, song.First, song.Last]);
        return L["{0} songs are called {1}: {2}.", songsOfOneName.Count, songsOfOneName[0].Song.Name, string.Join("; ", each)];
    }

    public string YearOf(MixEnum on)
    {
        return known.Years.GetValueOrDefault(on)?.ToString() ?? "";
    }

    public static string OneAfterTheOther(params string?[] sentences)
    {
        return string.Join(" ", sentences.OfType<string>());
    }

    private string HowManyCharts => page.Charts.Count == 1 ? L["{0} chart", 1] : L["{0} charts", page.Charts.Count];

    private string? Speed => SongFacts.SpeedOf(page.Song, L) is { } speed ? L["{0} BPM", speed] : null;

    private IEnumerable<string> Levels
    {
        get
        {
            var there = IsOnTheMix ? mix : page.Mixes[^1];
            if (there.HasTheOldScale()) yield break;
            foreach (var type in new[] { ChartType.Single, ChartType.Double })
            {
                var levels = page.Charts.Where(chart => chart.Chart.Type == type).SelectMany(chart => chart.Life).Where(on => on.Mix == there).Select(on => on.Level).ToArray();
                if (levels.Length == 0) continue;
                yield return levels.Min() == levels.Max() ? $"{type.GetShortHand()}{levels[0]}" : L["{0}{1} to {0}{2}", type.GetShortHand(), levels.Min(), levels.Max()];
            }
        }
    }

    private string InWords(SongRarity rare)
    {
        var (others, years, chart) = (rare.Others.ToString("N0"), rare.Years, rare.Chart?.DifficultyDisplay ?? "");
        return (rare.Kind, rare.Others) switch
        {
            (SongRarityKind.OnMoreMixes, 0) => L["No song has been on more mixes."],
            (SongRarityKind.OnMoreMixes, 1) => L["Only {0} song has been on more mixes.", others],
            (SongRarityKind.OnMoreMixes, _) => L["Only {0} songs have been on more mixes.", others],
            (SongRarityKind.MoreCharts, 0) => L["No song has more charts."],
            (SongRarityKind.MoreCharts, 1) => L["Only {0} song has more charts.", others],
            (SongRarityKind.MoreCharts, _) => L["Only {0} songs have more charts.", others],
            (SongRarityKind.AwayForLonger, 0) => L["It was away for {0} years. No song was away for longer.", years],
            (SongRarityKind.AwayForLonger, 1) => L["It was away for {0} years, and only {1} song was away for longer.", years, others],
            (SongRarityKind.AwayForLonger, _) => L["It was away for {0} years, and only {1} songs were away for longer.", years, others],
            (SongRarityKind.ChangedLevelMoreOften, 0) => L["No chart has changed level more often than its {0}.", chart],
            (SongRarityKind.ChangedLevelMoreOften, 1) => L["Only {0} chart has changed level more often than its {1}.", others, chart],
            (SongRarityKind.ChangedLevelMoreOften, _) => L["Only {0} charts have changed level more often than its {1}.", others, chart],
            (SongRarityKind.OneChartOnOneMix, _) => L["One chart, on one mix. Only {0} other songs are like that.", others],
            (SongRarityKind.OnOneMix, _) => L["It has only ever been on {0}.", rare.Mix!.Value.GetName()],
            (SongRarityKind.Faster, 0) => L["No song is faster."],
            (SongRarityKind.Faster, 1) => L["Only {0} song is faster.", others],
            (SongRarityKind.Faster, _) => L["Only {0} songs are faster.", others],
            (SongRarityKind.Slower, 0) => L["No song is slower."],
            (SongRarityKind.Slower, 1) => L["Only {0} song is slower.", others],
            _ => L["Only {0} songs are slower.", others]
        };
    }
}
