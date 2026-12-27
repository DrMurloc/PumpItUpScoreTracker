using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

public static class RiseLinkProof
{
    public static async Task<bool> IsInTheScoresOf(Guid userId, IMediator mediator)
    {
        foreach (var mix in Enum.GetValues<MixEnum>().Where(m => !m.UsesLegacyScoring()))
        {
            var charts = (await mediator.Send(new GetChartsQuery(mix))).ToDictionary(c => c.Id);
            if (!charts.Values.Any(c => c.Song.Channel.NeedsRiseLink())) continue;
            var scores = await mediator.Send(new GetPhoenixRecordsQuery(userId, mix));
            if (RiseLink.IsLinked(null, scores, charts)) return true;
        }

        return false;
    }
}
