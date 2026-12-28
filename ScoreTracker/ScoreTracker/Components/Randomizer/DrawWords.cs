using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Pql;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed class DrawWords(IStringLocalizer<App> L, PqlWords filters, FilterReadings readings,
    IReadOnlyDictionary<Guid, Chart> charts)
{
    private const int MostParts = 6;

    public string LevelsOf(DrawBucket bucket)
    {
        return Levels(readings[bucket.Filter].Levels);
    }

    public string Levels(IEnumerable<FilterLevel> levels)
    {
        return Levels(levels.Select(readings.FolderOf).ToHashSet());
    }

    public string Levels(IReadOnlySet<Folder> levels)
    {
        return LevelWords.Of(levels, readings.Folders, L);
    }

    public string LevelsInShort(IReadOnlySet<Folder> levels)
    {
        return LevelWords.InShort(levels, readings.Folders, L);
    }

    public string Also(DrawBucket bucket)
    {
        var spread = bucket.OneEach ? L["1 each"].Value : bucket.Odds is { } odds ? Odds(odds.Values.ToArray()) : null;
        return Capital(string.Join(", ",
            new[] { spread, readings[bucket.Filter].InShort }.Where(words => !string.IsNullOrEmpty(words))));
    }

    public string Asks(DrawBucket bucket)
    {
        var asks = L["{0} from {1}", bucket.Cards, LevelsOf(bucket)].Value;
        return Also(bucket) is { Length: > 0 } also ? $"{asks}, {also}" : asks;
    }

    public string Asks(DrawPlan plan)
    {
        return string.Join(", ", plan.Buckets.Select(Asks));
    }

    public string Aloud(DrawBucket bucket, int kept)
    {
        var asks = L[bucket.Cards == 1 ? "{0} card from {1}" : "{0} cards from {1}", bucket.Cards, LevelsOf(bucket)].Value;
        return string.Join(", ", new[] { asks, Also(bucket), Kept(kept) }.Where(words => !string.IsNullOrEmpty(words)));
    }

    public string? Kept(int cards)
    {
        return cards == 0 ? null : L[cards == 1 ? "Randomizer: {0} kept (one)" : "Randomizer: {0} kept", cards].Value;
    }

    public string ChartsIn(int charts)
    {
        return L[charts == 1 ? "{0} chart" : "{0} charts", charts.ToString("N0")];
    }

    public string NameOf(Chart chart)
    {
        return $"{chart.Song.Name} {LevelOf(chart)}";
    }

    public string LevelOf(Chart chart)
    {
        return chart.Type == ChartType.CoOp ? L["Co-op ×{0}", chart.PlayerCount] : chart.DifficultyString;
    }

    public string Listed(IReadOnlyList<string> names)
    {
        return names.Count < 2 ? string.Concat(names) : L["{0} and {1}", string.Join(", ", names.SkipLast(1)), names[^1]].Value;
    }

    public string FactsOf(Song song)
    {
        return string.Join(" · ", new[]
        {
            song.Type == SongType.Arcade ? null : L[SongTypeText.Name(song.Type)].Value,
            song.Bpm is { } bpm ? L["{0} BPM", BpmText.Of(bpm)].Value : null,
            song.Duration > TimeSpan.Zero ? $"{(int)song.Duration.TotalMinutes}:{song.Duration.Seconds:00}" : null
        }.OfType<string>());
    }

    public string? Rules(DrawPlan plan)
    {
        var unusual = new[]
        {
            plan.Order switch
            {
                DrawOrder.EasiestFirst => L["Easiest first"].Value,
                DrawOrder.HardestFirst => L["Hardest first"].Value,
                _ => null
            },
            plan.ChartsCanComeTwice ? L["charts can come twice"].Value : null,
            plan is { OneChartPerSong: false, ChartsCanComeTwice: false } ? L["songs can come twice"].Value : null
        }.OfType<string>().ToArray();
        return unusual.Length == 0 ? null : Capital(Listed(unusual));
    }

    public (string Long, string Short) Draw(LyingDraw now)
    {
        var comes = now.Next.Buckets.Where(bucket => bucket.Comes > 0).ToArray();
        if (now.Next.Buckets.Any(bucket => bucket.Mistake != null))
            return (AsMany(now.Draw.Plan.Buckets.Sum(bucket => bucket.Cards)), AsMany(now.Draw.Plan.Buckets.Sum(bucket => bucket.Cards)));
        if (comes.Length == 0) return (L["Nothing to draw"], L["Nothing to draw"]);
        var cards = AsMany(now.Next.Comes);
        return now.Next.IsTheWholeDraw || comes.Length > 1
            ? (cards, cards)
            : (L["Draw {0} from {1}", now.Next.Comes, Levels(LevelsThatCome(now, comes[0]))], cards);

        string AsMany(int many) => L["Draw {0}", many];
    }

    public string WhatIsMissing(DrawBucket bucket, NextOfBucket next)
    {
        if (next.Charts == 0) return L[readings[bucket.Filter].Also.Count > 0 ? "No chart fits all of this." : "No chart has this level."];
        if (next.LevelsWithoutAChart.Count > 0) return L["No chart fits at {0}.", EachOf(next.LevelsWithoutAChart)];
        if (next.LevelsWithNoneLeft.Count > 0) return L["Every chart at {0} is in this draw already.", EachOf(next.LevelsWithNoneLeft)];
        if (next.Charts < bucket.Cards) return L[next.Charts == 1 ? "Only {0} chart fits." : "Only {0} charts fit.", next.Charts];
        return L["The other charts that fit are in this draw already."];
    }

    public string NameOf(HelpfulChange change, NextOfBucket next)
    {
        return change.Kind switch
        {
            HelpfulChangeKind.WithoutACondition => L["Drop “{0}”", filters.InShort(change.Condition!)],
            HelpfulChangeKind.WithoutLevels => L["Without {0}", EachOf(next.LevelsWithNoneLeft)],
            _ => Levels(change.Levels)
        };
    }

    private string EachOf(IEnumerable<FilterLevel> levels)
    {
        return Listed(levels.Select(level => Levels([level])).ToArray());
    }

    private IEnumerable<FilterLevel> LevelsThatCome(LyingDraw now, NextOfBucket next)
    {
        if (now.Draw.Plan.Find(next.Bucket) is not { OneEach: true }) return next.Levels;
        var stay = now.Draw.Cards.Where(card => card.Bucket == next.Bucket && !next.StepsBack.Contains(card.Id) &&
                                                !next.OnTop.Contains(card.Id) && charts.ContainsKey(card.ChartId))
            .Select(card => FolderOf(charts[card.ChartId]));
        return next.Levels.Except(next.LevelsWithNoneLeft).Except(stay);
    }

    private string Odds(IReadOnlyList<int> parts)
    {
        var by = parts.Aggregate(0, (one, other) =>
        {
            while (other != 0) (one, other) = (other, one % other);
            return one;
        });
        var smallest = parts.Select(part => part / by).ToArray();
        return smallest.All(part => part == 1) ? L["even odds"]
            : parts.Count > MostParts ? L["own odds"]
            : L["odds {0}", string.Join(":", smallest)];
    }

    private static FilterLevel FolderOf(Chart chart)
    {
        var side = chart.Type.Category();
        return new FilterLevel(side, side == ChartTypeCategory.CoOp ? chart.PlayerCount : chart.Level);
    }

    private static string Capital(string words)
    {
        return words.Length == 0 ? words : char.ToUpper(words[0]) + words[1..];
    }
}
