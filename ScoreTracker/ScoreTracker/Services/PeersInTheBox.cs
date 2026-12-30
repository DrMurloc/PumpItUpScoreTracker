using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Web.Services;

public static class PeersInTheBox
{
    public static ScoreTracker.Components.PeerStanding Of(PeerStanding standing, IStringLocalizer L) =>
        new(standing.PeerCount, standing.Passed, standing.Better, standing.Sources.Select(source => BoardOf(source, L)).ToArray())
        {
            Broke = standing.Broke, PerfectGames = standing.PerfectGames, OfficialAsOf = standing.OfficialAsOf
        };

    private static PeerBoard BoardOf(PeerStandingSource source, IStringLocalizer L)
    {
        var (group, name) = source switch
        {
            { Kind: PeerSourceKind.Rivals } => (PeerGroup.Rivals, L["Rivals"]),
            { Kind: PeerSourceKind.CompetitiveLevel } => (PeerGroup.CompetitiveLevel, L["Competitive level ±0.5"]),
            { Kind: PeerSourceKind.Pumbility } => (PeerGroup.Pumbility, L["PUMBILITY peers"]),
            { IsWorld: true } => (PeerGroup.World, source.CommunityName ?? L["Community"]),
            { IsRegional: true } => (PeerGroup.Country, source.CommunityName ?? L["Community"]),
            _ => (PeerGroup.Community, source.CommunityName ?? L["Community"].Value)
        };
        return new PeerBoard(group, name, source.Members, source.Passed, source.Better) { FromOfficialBoards = source.FromOfficialBoard };
    }
}
