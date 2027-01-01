using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MixInAList(MixEnum Mix, int? Year, int Songs, int Charts, int NewSongs, IReadOnlyList<Song> Pictures);

[ExcludeFromCodeCoverage]
public sealed record MixPage(MixEnum Mix, DateOnly? CameOutOn)
{
    public int Songs { get; init; }

    public int Charts { get; init; }

    public int NewSongs { get; init; }

    public int MixesWithMoreCharts { get; init; }

    public int? Passed { get; init; }

    public IReadOnlyDictionary<(ChartType Type, int Level), int> Levels { get; init; } = new Dictionary<(ChartType, int), int>();

    public IReadOnlyList<UpdateInShort> Updates { get; init; } = [];

    public IReadOnlyList<SongsOfALetter> EverySong { get; init; } = [];

    public IReadOnlyList<MixEnum> Others { get; init; } = [];

    public WhatChanged? Changed { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record SongWithCharts(Song Song, IReadOnlyList<Chart> Charts)
{
    public IReadOnlyList<CreditPiece> Credit { get; init; } = [];
}

[ExcludeFromCodeCoverage]
public sealed record SongsOfALetter(string Letter, IReadOnlyList<SongWithCharts> Songs);

[ExcludeFromCodeCoverage]
public sealed record UpdateInShort(VersionStamp Name, bool IsTheRelease, int Songs, int Charts, IReadOnlyList<Song> Pictures);

[ExcludeFromCodeCoverage]
public sealed record UpdateAtAnAddress(UpdatePage? Page, bool IsTheRelease = false);

[ExcludeFromCodeCoverage]
public sealed record UpdatePage(VersionStamp Name, IReadOnlyList<SongWithCharts> NewSongs, IReadOnlyList<SongWithCharts> OlderSongs)
{
    public int Songs => NewSongs.Count + OlderSongs.Count;

    public int Charts => NewSongs.Concat(OlderSongs).Sum(song => song.Charts.Count);

    public int NeverSeenBefore { get; init; }

    public Chart? Hardest { get; init; }

    public UpdateInShort? Before { get; init; }

    public UpdateInShort? After { get; init; }
}
