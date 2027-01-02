using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PeopleListPage(IReadOnlyList<PersonInAList> People, int Count, int Number, int MostOfOne) : ListPage(Count, Number);

[ExcludeFromCodeCoverage]
public sealed record PersonInAList(Name Name, string Address, int Made)
{
    public string? As { get; init; }

    public Song? OnlySong { get; init; }

    public int? From { get; init; }

    public int? To { get; init; }

    public IReadOnlyList<Song> Songs { get; init; } = [];

    public IReadOnlyDictionary<(ChartType Type, int Level), int> Levels { get; init; } = new Dictionary<(ChartType, int), int>();
}

public enum PeopleListSort
{
    Made,
    Name,
    First
}
