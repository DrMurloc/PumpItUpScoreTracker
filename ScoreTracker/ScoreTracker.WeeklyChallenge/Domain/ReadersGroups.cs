using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.WeeklyChallenge.Domain;

internal sealed class ReadersGroups(PlayerAudience audience, IEnumerable<Guid> publicPlayersOfTheCountry)
{
    public static readonly ReadersGroups None = new(PlayerAudience.Anonymous, []);

    private readonly HashSet<Guid> _countrymen = publicPlayersOfTheCountry.Where(player => player != audience.ViewerId).ToHashSet();

    public IEnumerable<Guid> Everybody => audience.RivalTargetIds.Concat(audience.SharedCommunitiesByMember.Keys).Concat(_countrymen).Where(player => player != audience.ViewerId).Distinct();

    public WeekAcquaintance? Of(Guid player)
    {
        if (player == audience.ViewerId) return null;
        var known = new WeekAcquaintance(audience.RivalTargetIds.Contains(player), audience.SharedCommunitiesByMember.ContainsKey(player), _countrymen.Contains(player));
        return known is { IsRival: false, SharesACommunity: false, IsFromYourCountry: false } ? null : known;
    }

    public IEnumerable<PlayersGroup> All()
    {
        var groups = new List<PlayersGroup>();
        if (audience.RivalTargetIds.Count > 0) groups.Add(new PlayersGroup(WeekCrowd.Rivals, null, player => audience.RivalTargetIds.Contains(player)));
        var withOthers = audience.SharedCommunitiesByMember.Values.SelectMany(communities => communities).ToHashSet();
        groups.AddRange(audience.Communities.Where(withOthers.Contains).Select(community => new PlayersGroup(WeekCrowd.Community, community,
            player => audience.SharedCommunitiesByMember.GetValueOrDefault(player)?.Contains(community) == true)));
        if (_countrymen.Count > 0) groups.Add(new PlayersGroup(WeekCrowd.Country, null, _countrymen.Contains));
        if (groups.Count > 0) groups.Add(new PlayersGroup(WeekCrowd.Known, null, player => Of(player) != null));
        return groups;
    }
}

internal sealed record PlayersGroup(WeekCrowd Crowd, Name? Community, Func<Guid, bool> Has);
