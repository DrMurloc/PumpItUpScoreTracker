using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Contracts;

public enum WayToLook
{
    Fits,
    Here,
    All
}

[ExcludeFromCodeCoverage]
public abstract record ArtistQuestion(string Address, MixEnum InView, Guid? UserId)
{
    public IReadOnlyList<MixEnum>? Mixes { get; init; }

    public string? Filter { get; init; }

    public WayToLook? Way { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record ArtistAtAnAddress<TPage>(TPage? Page, string? LeadsTo = null) where TPage : ArtistPage;

[ExcludeFromCodeCoverage]
public abstract record ArtistPage(Name Name, string Address, KnownMixes Known)
{
    public IReadOnlyList<string> AlsoAs { get; init; } = [];

    public int HaveMadeMore { get; init; }

    public int Songs { get; init; }

    public int Charts { get; init; }

    public int WithOthers { get; init; }

    public int? From { get; init; }

    public int? To { get; init; }

    public int ChartsOnTheMix { get; init; }

    public int? PassedOnTheMix { get; init; }

    public PersonInShort? SameName { get; init; }

    public WayToLook Way { get; init; }

    public IReadOnlyList<(WayToLook Way, int Count)> Ways { get; init; } = [];

    public PlayersCharts? Theirs { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record SongArtistPage(Name Name, string Address, KnownMixes Known) : ArtistPage(Name, Address, Known)
{
    public IReadOnlyList<SongsOfAMix> Came { get; init; } = [];

    public int SongsOnTheMix { get; init; }

    public MixEnum LastOn { get; init; }

    public Name? AlwaysWith { get; init; }

    public IReadOnlyList<PersonInShort> Steppers { get; init; } = [];

    public IReadOnlyList<PersonInShort> Others { get; init; } = [];

    public IReadOnlyList<SongInAList> Shown { get; init; } = [];
}

[ExcludeFromCodeCoverage]
public sealed record SongsOfAMix(MixEnum Mix, IReadOnlyList<SongOfAnArtist> Songs);

[ExcludeFromCodeCoverage]
public sealed record SongOfAnArtist(Song Song, bool IsOnTheMix);

[ExcludeFromCodeCoverage]
public sealed record StepArtistPage(Name Name, string Address, KnownMixes Known, Chart Hardest) : ArtistPage(Name, Address, Known)
{
    public Song? OnlySongOfTheName { get; init; }

    public IReadOnlyList<SkillOfAnArtist> Skills { get; init; } = [];

    public IReadOnlyDictionary<(ChartType Type, int Level), int> Levels { get; init; } = new Dictionary<(ChartType, int), int>();

    public IReadOnlyList<ChartOfASong> MostPlayed { get; init; } = [];
}

[ExcludeFromCodeCoverage]
public sealed record SkillOfAnArtist(ChartBadge Badge, double Share, double Everybodys)
{
    public bool IsLess => Share < Everybodys;
}
