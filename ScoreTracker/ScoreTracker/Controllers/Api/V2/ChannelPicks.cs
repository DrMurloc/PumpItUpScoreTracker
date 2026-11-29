using MediatR;
using Microsoft.AspNetCore.Mvc;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Controllers.Api.V2;

/// <summary>
///     The <c>channel</c> parameter, resolved once for the chart reads and the song read so they
///     cannot disagree (CHANNEL-006, CHANNEL-007, CHANNEL-008, CHANNEL-009): a comma list or a repeated parameter of
///     tokens from <c>/api/v2/channels</c>, any-of. A token that is not a channel, or one the mix
///     does not offer — <c>JMusic</c> on Phoenix 2 — is a 400 pointing at the list.
/// </summary>
internal static class ChannelPicks
{
    public static async Task<(IReadOnlySet<Channel>? Picked, ObjectResult? Problem)> Resolve(IMediator mediator,
        MixEnum mix, string[]? channels, Func<string, string, string?, ObjectResult> problem)
    {
        var (picked, invalid) = Picks.Resolve<Channel>(channels, "invalid-channel", "channel", problem);
        if (picked is null) return (null, invalid);

        var offered = (await mediator.Send(new GetMixChannelsQuery(mix))).Select(c => c.Channel).ToHashSet();
        var missing = picked.FirstOrDefault(c => !offered.Contains(c), (Channel)(-1));
        if ((int)missing >= 0)
            return (null, problem("invalid-channel", $"'{missing}' is not a channel of this mix.",
                $"The channels of {mix} are listed by /api/v2/channels?mix={mix}."));

        return (picked, null);
    }

    /// <summary>A song with no channel on the mix never matches a pick; no pick matches everything.</summary>
    public static bool Matches(Chart chart, IReadOnlySet<Channel>? picked)
    {
        return picked is null || (chart.Song.Channel is { } channel && picked.Contains(channel));
    }
}
