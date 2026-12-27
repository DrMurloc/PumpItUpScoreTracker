using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain;

internal sealed record RecapPlayer(
    Guid Id,
    Guid? SecondAccountOf,
    PlayerScores Scores,
    ScoreJournalEntry? LastDatedPhoenixPlayBefore,
    IReadOnlyList<DateTimeOffset> Imports,
    IReadOnlyDictionary<MixEnum, IReadOnlyList<AccountPlacement>> WorldPlaces,
    IReadOnlyList<DayEntry> DailySteps,
    PlayerStatsRecord? Ratings,
    Name? Country,
    bool ShowsHardmode,
    IReadOnlyList<Name> Titles)
{
    public bool IsSecondAccount => SecondAccountOf != null;

    public DateTimeOffset? FirstSeen { get; init; }

    public int SeenBefore { get; init; }

    public RatedOnPhoenix PhoenixRatings { get; init; } = RatedOnPhoenix.Never;

    public IReadOnlySet<Guid> WorldBoards { get; init; } = new HashSet<Guid>();

    public int WorldBoardsOfTheTime { get; init; }

    public IReadOnlyList<WeekOnBoards> WeeksOnWorldBoards { get; init; } = Array.Empty<WeekOnBoards>();

    public int TitlesOnPhoenix { get; init; }

    public IReadOnlyList<PlayerOnMix> OnOlderMixes { get; init; } = Array.Empty<PlayerOnMix>();

    public IReadOnlyList<AccountPlacement> PlacesInTheWorld => WorldPlaces.GetValueOrDefault(MixEnum.Phoenix2) ?? Array.Empty<AccountPlacement>();

    public IEnumerable<PlayerOnMix> OnEveryMix()
    {
        return Scores.Mixes.Values.Concat(OnOlderMixes);
    }
}
