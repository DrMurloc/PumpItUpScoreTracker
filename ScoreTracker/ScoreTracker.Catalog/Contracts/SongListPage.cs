using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record SongListPage(IReadOnlyList<SongInAList> Songs, int Count, int Number, KnownMixes Known) : ListPage(Count, Number);

[ExcludeFromCodeCoverage]
public sealed record SongInAList(Song Song, IReadOnlyList<MixEnum> Mixes, IReadOnlyList<Chart> Charts, IReadOnlyList<Chart> Others)
{
    public IReadOnlyCollection<MixEnum>? Lit { get; init; }

    public IReadOnlyList<CreditPiece> Credit { get; init; } = [];
}

public enum SongListSort
{
    Name,
    FirstMix,
    MixesItWasOn,
    ChartsFound,
    Bpm,
    Length
}
