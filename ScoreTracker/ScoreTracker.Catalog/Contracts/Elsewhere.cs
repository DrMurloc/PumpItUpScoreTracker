using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record Elsewhere(IReadOnlyList<SongToFind> Songs, IReadOnlyList<PersonToFind> SongArtists, IReadOnlyList<PersonToFind> StepArtists)
{
    public IReadOnlyList<SongToFind> OnTheMix { get; init; } = [];
}

[ExcludeFromCodeCoverage]
public sealed record SongToFind(Song Song, MixEnum LastOn, string? Artist, bool HasANamesake);

[ExcludeFromCodeCoverage]
public sealed record PersonToFind(Name Name, string Address, int Made, bool IsOnTheMix, IReadOnlyList<Song> Songs)
{
    public IReadOnlyList<string> KnownAs { get; init; } = [];

    public IReadOnlyList<string> AlsoIn { get; init; } = [];
}
