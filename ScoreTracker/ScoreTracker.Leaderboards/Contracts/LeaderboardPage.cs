using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Leaderboards.Contracts;

[ExcludeFromCodeCoverage]
public sealed record LeaderboardsSummary(DateTimeOffset ReadAt, int Players);

[ExcludeFromCodeCoverage]
public sealed record LeaderboardRow(int Place, User Player, PlayerVisibility Seen, double Figure,
    PlayerFigures Figures, int? PlaceOnMonday = null);

[ExcludeFromCodeCoverage]
public sealed record LeaderboardStanding(int Place, int Page);

[ExcludeFromCodeCoverage]
public sealed record LeaderboardPage(
    LeaderboardsSummary Summary,
    IReadOnlyList<LeaderboardKind> Boards,
    LeaderboardKind Board,
    LeaderboardFilter Filter,
    IReadOnlyList<LeaderboardRow> Rows,
    int Players,
    int Page,
    int Pages,
    LeaderboardStanding? Standing,
    Name? Country,
    IReadOnlyList<Name> Communities,
    BoardsSoFar SoFar)
{
    public const int Size = 50;

    public IReadOnlyList<LeaderboardKind> Numbers { get; init; } = Array.Empty<LeaderboardKind>();

    public PlayerFigures? Yours { get; init; }

    public static int PageOf(int index)
    {
        return index / Size + 1;
    }
}
