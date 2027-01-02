using System.Text.RegularExpressions;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Domain.Songs;

internal sealed partial class SongIndex
{
    private const double RareEnough = .1;
    private const double OneMixAlone = .05;
    private const int FewMixes = 5;
    private const int FewCharts = 9;
    private const int AShortWhile = 3;
    private const int FewChanges = 2;
    private const int FastestAndSlowest = 12;

    private readonly IReadOnlyDictionary<MixEnum, DateOnly?> _began;
    private readonly IReadOnlyDictionary<Guid, Entry> _songs;
    private readonly int[] _levelChanges;
    private readonly ILookup<string, Entry> _byStem;
    private readonly ILookup<(MixEnum, VersionStamp?), Entry> _byUpdate;

    public SongIndex(ChartCatalog catalog)
    {
        var all = Enum.GetValues<MixEnum>();
        _began = all.ToDictionary(mix => mix, mix => catalog.VersionsOf(mix).Min(version => version.ReleaseDate));
        Known = new KnownMixes(all.Where(mix => catalog.In(mix).Values.Any(chart => !chart.IsGhost)).ToHashSet(),
            _began.ToDictionary(mix => mix.Key, mix => mix.Value?.Year),
            all.ToDictionary(mix => mix, mix => catalog.In(mix).Values.Where(chart => !chart.IsGhost)
                .Select(chart => chart.AddedIn).MinBy(version => version?.SortOrder ?? int.MinValue)));
        var songs = catalog.Songs.Select(song => song.WithoutGhosts()).OfType<SongLineage>()
            .OrderBy(song => song.Song.Name).ThenBy(song => song.Id).ToArray();
        (SongArtists, StepArtists) = (People.WhoMadeTheSongs("/Artists", songs), People.WhoMadeTheSteps("/StepArtists", songs));
        var entries = songs.Select(song => new Entry(song, song.GetMixes(),
            Artists.WhoMade(song.Song).Select(artist => SongArtists.Called(artist)!).ToArray(), CreditOf(song.Song), LongestAway(song))).ToArray();
        _songs = entries.ToDictionary(song => song.Lineage.Id);
        _levelChanges = entries.SelectMany(song => song.Lineage.Charts).Select(ChangesOf).ToArray();
        _byStem = entries.ToLookup(song => StemOf(song.Lineage.Song));
        _byUpdate = entries.SelectMany(song => song.Lineage.Charts.Select(chart => chart.In(song.Mixes[0])).OfType<Chart>()
                .Select(chart => (Update: (chart.Mix, chart.AddedIn), song)).Distinct())
            .ToLookup(each => each.Update, each => each.song);
    }

    public KnownMixes Known { get; }

    public People SongArtists { get; }

    public People StepArtists { get; }

    public People Of(Listed people)
    {
        return people == Listed.StepArtists ? StepArtists : SongArtists;
    }

    public SongPage PageOf(SongLineage song, MixEnum mix, IReadOnlyList<SongLineage> twins)
    {
        var entry = _songs[song.Id];
        return new SongPage(WithItsChannel(song, entry.Mixes, mix), entry.Mixes, [])
        {
            Artists = entry.Artists.Select(artist => artist.Name).ToArray(),
            Credit = entry.Credit,
            StepsCredit = song.Charts is [var only] ? StepsCreditOf(only.On[0]) : [],
            Rarity = RarityOf(entry, mix),
            OtherCuts = InShort(_byStem[StemOf(song.Song)].Where(other => other != entry && twins.All(twin => twin.Id != other.Lineage.Id))
                .OrderBy(other => other.Lineage.Song.Type), mix),
            Twins = InShort(twins.Where(twin => twin.Id != song.Id).Select(twin => _songs[twin.Id]), mix),
            Story = entry.Mixes.Count > 1 ? SongStory.Of(song, Known.WithSongs) : [],
            MoreByItsArtists = entry.Artists.Select(artist => new SongsByAnArtist(artist.Name, InShort(artist.Songs.Select(theirs => _songs[theirs.Id])
                .Where(other => other != entry).OrderByDescending(other => other.Mixes.Count), mix), artist.Page)).ToArray(),
            CameWith = WhatCameWith(entry, mix)
        };
    }

    public SongInShort InShort(SongLineage song, MixEnum mix)
    {
        return InShort(_songs[song.Id], mix);
    }

    public Song SongOf(Guid song)
    {
        return _songs[song].Lineage.Song;
    }

    public IReadOnlyList<ChartLineage> ChartsOf(Guid song)
    {
        return _songs[song].Lineage.Charts;
    }

    public IReadOnlyList<MixEnum> MixesOf(Guid song)
    {
        return _songs[song].Mixes;
    }

    public IReadOnlyList<CreditPiece> CreditOf(Guid song)
    {
        return _songs[song].Credit;
    }

    public IReadOnlyList<Person> ArtistsOf(Guid song)
    {
        return _songs[song].Artists;
    }

    public IReadOnlyList<Person> SteppersOf(ChartLineage chart)
    {
        return StepArtists.Behind(chart.On[0].StepArtist);
    }

    public DateOnly? CameOutOn(ChartLineage chart)
    {
        return chart.On[0].AddedIn?.ReleaseDate ?? _began[chart.On[0].Mix];
    }

    public DateOnly? CameOutOn(Guid song)
    {
        var (lineage, debut) = (_songs[song].Lineage, _songs[song].Mixes[0]);
        return lineage.Charts.Select(chart => chart.In(debut)?.AddedIn?.ReleaseDate).Min() ?? _began[debut];
    }

    public SongOfAChart? SongInNumbers(Guid song)
    {
        return _songs.TryGetValue(song, out var entry) ? new SongOfAChart(entry.Lineage.Song, entry.Lineage.Charts.Count)
        {
            Credit = entry.Credit,
            Artists = entry.Artists.Select(artist => new PersonInShort(artist.Name, artist.Page, artist.Made)).ToArray()
        } : null;
    }

    public IReadOnlyList<CreditPiece> StepsCreditOf(Chart chart)
    {
        return chart.StepArtist is { } credit && credit != Artists.NoCredit ? StepArtists.Linked(Artists.OfSteps.Pieces(credit)) : [];
    }

    private IReadOnlyList<CreditPiece> CreditOf(Song song)
    {
        if (song.Artist != Artists.NoCredit) return SongArtists.Linked(Artists.OfSongs.Pieces(song.Artist));
        return Artists.WhoMade(song).SelectMany((artist, at) => at == 0 ? SongArtists.Linked([(artist, artist)]) : SongArtists.Linked([(", ", null), (artist, artist)])).ToArray();
    }

    private static SongInShort InShort(Entry song, MixEnum mix)
    {
        return new SongInShort(song.Lineage.Song, song.Mixes, song.Lineage.Charts.Select(chart => chart.ReadOn(mix)).ToArray()) { Credit = song.Credit };
    }

    private static SongInShort[] InShort(IEnumerable<Entry> songs, MixEnum mix)
    {
        return songs.Select(song => InShort(song, mix)).ToArray();
    }

    private static Song WithItsChannel(SongLineage song, IReadOnlyList<MixEnum> mixes, MixEnum mix)
    {
        return song.Song with { Channel = ChannelOn(mix) ?? ChannelOn(mixes[^1]) };

        Channel? ChannelOn(MixEnum on)
        {
            return song.Charts.Select(chart => chart.In(on)?.Song.Channel).FirstOrDefault(channel => channel != null);
        }
    }

    public (MixEnum Mix, VersionStamp? Update) CameWith(Guid song)
    {
        var debut = _songs[song].Mixes[0];
        return (debut, _songs[song].Lineage.Charts.Select(chart => chart.On[0]).Where(chart => chart.Mix == debut)
            .Select(chart => chart.AddedIn).OrderBy(version => version?.ReleaseDate ?? DateOnly.MaxValue)
            .ThenBy(version => version?.SortOrder ?? int.MaxValue).First());
    }

    private SongsOfTheSameUpdate WhatCameWith(Entry song, MixEnum mix)
    {
        var (debut, update) = CameWith(song.Lineage.Id);
        return new SongsOfTheSameUpdate(debut, update, update == null || update == Known.FirstUpdates[debut],
            _songs.Values.Count(other => other.Lineage.Charts.Any(chart => chart.In(debut) is { } there && there.AddedIn == update)),
            InShort(_byUpdate[(debut, update)].Where(other => other != song), mix));
    }

    private SongRarity? RarityOf(Entry song, MixEnum mix)
    {
        return Facts().Where(fact => fact.Share < RareEnough).OrderBy(fact => fact.Share).Select(fact => fact.Rarity).FirstOrDefault();

        IEnumerable<(double Share, SongRarity Rarity)> Facts()
        {
            var (mixes, charts) = (song.Mixes.Count, song.Lineage.Charts);
            if (mixes > FewMixes) yield return Among(SongRarityKind.OnMoreMixes, other => other.Mixes.Count > mixes);
            if (charts.Count > FewCharts) yield return Among(SongRarityKind.MoreCharts, other => other.Lineage.Charts.Count > charts.Count);
            if (song.YearsAway > AShortWhile)
                yield return Among(SongRarityKind.AwayForLonger, other => other.YearsAway > song.YearsAway) is var (share, away)
                    ? (share, away with { Years = song.YearsAway })
                    : default;
            var moved = charts.InTheSongsOrder(chart => chart.ReadOn(mix)).MaxBy(ChangesOf)!;
            if (ChangesOf(moved) is var changes and > FewChanges)
            {
                var more = _levelChanges.Count(other => other > changes);
                yield return ((double)more / _levelChanges.Length,
                    new SongRarity(SongRarityKind.ChangedLevelMoreOften, more) { Chart = moved.ReadOn(mix) });
            }

            if (mixes == 1 && charts.Count == 1)
                yield return (0, new SongRarity(SongRarityKind.OneChartOnOneMix,
                    _songs.Values.Count(other => other != song && other.Mixes.Count == 1 && other.Lineage.Charts.Count == 1)));
            else if (mixes == 1)
                yield return (OneMixAlone, new SongRarity(SongRarityKind.OnOneMix, 0) { Mix = song.Mixes[0] });
            if (song.Lineage.Song.Bpm is not { } bpm) yield break;
            var (faster, slower) = (HowMany(other => other.Lineage.Song.Bpm?.Max > bpm.Max), HowMany(other => other.Lineage.Song.Bpm?.Min < bpm.Min));
            if (faster < FastestAndSlowest) yield return (ShareOf(faster + 1), new SongRarity(SongRarityKind.Faster, faster));
            if (slower < FastestAndSlowest) yield return (ShareOf(slower + 1), new SongRarity(SongRarityKind.Slower, slower));
        }

        int HowMany(Func<Entry, bool> are)
        {
            return _songs.Values.Count(are);
        }

        double ShareOf(int songs)
        {
            return (double)songs / _songs.Count;
        }

        (double, SongRarity) Among(SongRarityKind kind, Func<Entry, bool> areMore)
        {
            var others = HowMany(areMore);
            return (ShareOf(others), new SongRarity(kind, others));
        }
    }

    private static int ChangesOf(ChartLineage chart)
    {
        return PqlLife.LevelChangesIn(chart.On) ?? 0;
    }

    private int LongestAway(SongLineage song)
    {
        var mixes = song.GetMixes().Where(mix => !mix.IsBesideTheMainLine()).ToArray();
        return mixes.Zip(mixes.Skip(1), (last, next) => next.GetMixBefore() == last ? 0 : Known.Years[next] - Known.Years[last] ?? 0)
            .DefaultIfEmpty().Max();
    }

    private static string StemOf(Song song)
    {
        var words = NameLetters.WordsOf(ItsCut().Replace(song.Name, ""));
        return words.Count == 0 ? song.Name : string.Concat(words.Select(word => word.Letters));
    }

    [GeneratedRegex(@"\s*[-(]\s*(?:short cut|full song|full version)\s*[-)]?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 1000)]
    private static partial Regex ItsCut();

    private sealed record Entry(SongLineage Lineage, IReadOnlyList<MixEnum> Mixes, IReadOnlyList<Person> Artists, IReadOnlyList<CreditPiece> Credit, int YearsAway)
    {
        public bool Equals(Entry? other)
        {
            return ReferenceEquals(this, other);
        }

        public override int GetHashCode()
        {
            return Lineage.Id.GetHashCode();
        }
    }
}
