using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class TheirGroups
{
    private const int WorldBoardsToTell = 3;
    private const int PlayersOfACommunity = 5;
    private const int PlayersOfATitle = 3;

    private static readonly IReadOnlySet<PlayerType2026> WithoutATitle = new HashSet<PlayerType2026>
        { PlayerType2026.PassPusher, PlayerType2026.Specialist, PlayerType2026.WildCard };

    public static FlagSlide? Flag(PlayersYear year, PeopleTheyKnow people, Others others)
    {
        if (year.Player.Country?.ToString() is not { } country) return null;

        var underIt = others.UnderTheirFlag().Where(player => player.IsOnPhoenix2).Select(player => player.Person).ToArray();
        return new FlagSlide(country, people.InOrder(underIt).Select(others.Everybody.SomebodyCalled).ToArray(), underIt.Count(people.Know))
        {
            WorldBoards = year.Player.WorldBoards.Count >= WorldBoardsToTell
                && Groups.IsRanked(year.Crowd.People.Where(player => player.Country == year.Player.Country))
                ? year.Player.WorldBoards.Count
                : null
        };
    }

    public static CommunitySlide? Community(TheirYear year, PeopleTheyKnow people, ChosenType? type, Everybody everybody)
    {
        var onPhoenix2 = people.Communities
            .Select(community => (community.Id, Others: community.Others.Where(member => member.IsOnPhoenix2)
                .Select(member => member.Person).ToArray()))
            .Where(community => community.Others.Length > 0)
            .OrderByDescending(community => community.Others.Sum(people.SongsWith))
            .ThenByDescending(community => community.Others.Length).ThenBy(community => community.Id).ToArray();
        if (onPhoenix2.Length == 0) return null;

        var (id, others) = onPhoenix2[0];
        return new CommunitySlide(id, people.InOrder(others).Select(everybody.SomebodyCalled).ToArray(),
            others.Length + (year.IsOnRiseAlone || year.IsOnPhoenix2 ? 1 : 0))
        {
            PlayersOnRise = year.IsOnRiseAlone
                ? 1 + people.Communities.First(community => community.Id == id).Others.Count(member => member.IsOnRise)
                : null,
            NobodyDoesItMore = NobodyDoesItMoreThan(year.Year, type, others, everybody)
        };
    }

    private static bool NobodyDoesItMoreThan(PlayersYear year, ChosenType? type, IReadOnlyCollection<Guid> others, Everybody everybody)
    {
        return type is { Behind: { } badge } && !WithoutATitle.Contains(type.Type) && others.Count + 1 >= PlayersOfACommunity
            && others.Count(other => everybody.TypeOf(other) == type.Type) + 1 >= PlayersOfATitle
            && !year.Crowd.Ranks.IsAnybodyAheadOf(year, badge, others);
    }
}
