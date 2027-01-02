using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record KnownMixes(IReadOnlyCollection<MixEnum> WithSongs, IReadOnlyDictionary<MixEnum, int?> Years,
    IReadOnlyDictionary<MixEnum, VersionStamp?> FirstUpdates);

[ExcludeFromCodeCoverage]
public sealed record ChartOfASong(Chart Chart, IReadOnlyList<ChartOnAMix> Life);

[ExcludeFromCodeCoverage]
public sealed record SongInShort(Song Song, IReadOnlyList<MixEnum> Mixes, IReadOnlyList<Chart> Charts)
{
    public IReadOnlyList<CreditPiece> Credit { get; init; } = [];
}

[ExcludeFromCodeCoverage]
public sealed record SongPage(Song Song, IReadOnlyList<MixEnum> Mixes, IReadOnlyList<ChartOfASong> Charts)
{
    public IReadOnlyList<Name> Artists { get; init; } = [];

    public IReadOnlyList<CreditPiece> Credit { get; init; } = [];

    public IReadOnlyList<CreditPiece> StepsCredit { get; init; } = [];

    public SongRarity? Rarity { get; init; }

    public IReadOnlyList<SongInShort> OtherCuts { get; init; } = [];

    public IReadOnlyList<SongInShort> Twins { get; init; } = [];

    public IReadOnlyList<SongStoryLine> Story { get; init; } = [];

    public IReadOnlyList<SongsByAnArtist> MoreByItsArtists { get; init; } = [];

    public SongsOfTheSameUpdate? CameWith { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record SongsAtAnAddress(KnownMixes Known, SongPage? Page, IReadOnlyList<SongInShort> SharedBy);

[ExcludeFromCodeCoverage]
public sealed record SongsByAnArtist(Name Artist, IReadOnlyList<SongInShort> Songs, string? Address = null);

[ExcludeFromCodeCoverage]
public sealed record SongsOfTheSameUpdate(MixEnum Mix, VersionStamp? Update, bool IsTheMixsFirst, int SongsInAll, IReadOnlyList<SongInShort> Songs);

public enum SongRarityKind
{
    OnMoreMixes,
    MoreCharts,
    AwayForLonger,
    ChangedLevelMoreOften,
    OneChartOnOneMix,
    OnOneMix,
    Faster,
    Slower
}

[ExcludeFromCodeCoverage]
public sealed record SongRarity(SongRarityKind Kind, int Others)
{
    public int Years { get; init; }

    public Chart? Chart { get; init; }

    public MixEnum? Mix { get; init; }
}

public enum SongEvent
{
    ArrivesWith,
    New,
    Joins,
    Back,
    BackAfterABreak,
    NewScale,
    Rerated,
    Uprated,
    Downrated,
    Gone
}

[ExcludeFromCodeCoverage]
public sealed record SongStoryLine(IReadOnlyList<MixEnum> Mixes, bool WasThere, IReadOnlyList<SongStoryEvent> Events);

[ExcludeFromCodeCoverage]
public sealed record SongStoryEvent(SongEvent What, IReadOnlyList<ChartInAStory> Charts);

[ExcludeFromCodeCoverage]
public sealed record ChartInAStory(Chart Chart, Chart? Before = null);

[ExcludeFromCodeCoverage]
public sealed record MostPlayedChart(Chart Chart, int Players);

[ExcludeFromCodeCoverage]
public sealed record SongOfAChart(Song Song, int Charts)
{
    public IReadOnlyList<PersonInShort> Artists { get; init; } = [];

    public IReadOnlyList<CreditPiece> Credit { get; init; } = [];

    public IReadOnlyList<CreditPiece> StepsCredit { get; init; } = [];
}
