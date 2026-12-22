using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Application;

internal sealed class MixStandingsReader(
    IPlayerStatsReader ratings,
    IScoreReader scores,
    IPlayerNumberRepository numbers,
    IChartRepository charts,
    IUserReader users,
    IMemoryCache cache,
    IDateTimeOffsetAccessor dateTime)
{
    private static readonly TimeSpan KeptFor = TimeSpan.FromMinutes(1);

    private static readonly PlayerNumberKind[] NumbersOnBoards =
    {
        PlayerNumberKind.CoOpPasses, PlayerNumberKind.ChartFirsts, PlayerNumberKind.ChartsPlayed,
        PlayerNumberKind.ChartsThatCount
    };

    public async Task<MixStandings> Read(MixEnum mix, CancellationToken cancellationToken)
    {
        return (await cache.GetOrCreateAsync(CacheKeys.Mix(nameof(MixStandingsReader), mix), async entry =>
        {
            var readAt = dateTime.Now;
            entry.AbsoluteExpiration = readAt + KeptFor;
            var figures = mix.HasPumbility()
                ? await FromRatings(mix, cancellationToken)
                : await FromLegacyScores(mix, cancellationToken);
            var players = await users.GetUsers(figures.Keys, cancellationToken);
            return new MixStandings(readAt, players.Select(u => new RankedPlayer(u, figures[u.Id])).ToArray());
        }))!;
    }

    private async Task<IReadOnlyDictionary<Guid, PlayerFigures>> FromRatings(MixEnum mix,
        CancellationToken cancellationToken)
    {
        var kinds = NumbersOnBoards.Where(k => k.IsOn(mix)).ToArray();
        var counted = await numbers.GetNumbers(mix, kinds, cancellationToken);
        var perfectGameOnEachCoOp = PlayerFiguresOf.PerfectGameOnEach(mix,
            await charts.GetCoOpCharts(mix, cancellationToken));
        return (await ratings.GetEveryonesStats(mix, cancellationToken))
            .ToDictionary(r => r.Ratings.UserId, r => PlayerFiguresOf.Ratings(mix, r.Ratings, r.Hardmode,
                counted[r.Ratings.UserId], perfectGameOnEachCoOp));
    }

    private async Task<IReadOnlyDictionary<Guid, PlayerFigures>> FromLegacyScores(MixEnum mix,
        CancellationToken cancellationToken)
    {
        return (await scores.GetEveryonesLegacyTotals(mix, cancellationToken))
            .ToDictionary(t => t.UserId, PlayerFiguresOf.LegacyScores);
    }
}
