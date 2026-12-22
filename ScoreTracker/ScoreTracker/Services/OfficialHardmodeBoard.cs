using System.Diagnostics.CodeAnalysis;
using MediatR;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.HomeDashboard;

namespace ScoreTracker.Web.Services;

[ExcludeFromCodeCoverage]
public sealed record OfficialHardmodePlayer(OfficialHardmodeRow Row, RecapPlayerType? Playstyle, bool IsYourRival);

public static class OfficialHardmodeBoard
{
    public static async Task<IReadOnlyList<OfficialHardmodePlayer>> Read(IMediator mediator, CommunityGlowReader glow,
        MixEnum mix, ChartType? pool)
    {
        var rows = await mediator.Send(new GetOfficialHardmodeBoardQuery(mix, pool));
        var rivalTags = await glow.GetMyRivalTags(mix);

        var rankings = await mediator.Send(new GetOfficialRankingsQuery(mix, RankingsType(pool)));
        var playstyles = rankings.Rankings
            .Where(r => r.PlayerType != null)
            .GroupBy(r => r.Player.PlayerId)
            .ToDictionary(g => g.Key, g => g.First().PlayerType);

        return rows.Select(r => new OfficialHardmodePlayer(r, playstyles.GetValueOrDefault(r.Player.PlayerId),
                rivalTags.Contains(r.Player.Username)))
            .ToArray();
    }

    private static string RankingsType(ChartType? pool)
    {
        return pool switch
        {
            ChartType.Single => "Singles",
            ChartType.Double => "Doubles",
            _ => "All"
        };
    }
}
