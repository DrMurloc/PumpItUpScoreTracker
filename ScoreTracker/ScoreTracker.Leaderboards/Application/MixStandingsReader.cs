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
    ILeaderboardMondayRepository mondays,
    IChallengeEntryReader entries,
    IChartRepository charts,
    IUserReader users,
    IMemoryCache cache,
    IDateTimeOffsetAccessor dateTime)
{
    private static readonly TimeSpan KeptFor = TimeSpan.FromMinutes(1);

    private static readonly PlayerNumberKind[] NumbersOnBoards =
    {
        PlayerNumberKind.CoOpPasses, PlayerNumberKind.ChartFirsts, PlayerNumberKind.ChartsPlayed,
        PlayerNumberKind.ChartsThatCount, PlayerNumberKind.WeeklyCharts, PlayerNumberKind.BestWeek,
        PlayerNumberKind.DailyStep
    };

    public async Task<MixStandings> Read(MixEnum mix, CancellationToken cancellationToken)
    {
        return (await cache.GetOrCreateAsync(CacheKeys.Mix(nameof(MixStandingsReader), mix), entry =>
        {
            entry.AbsoluteExpiration = dateTime.Now + KeptFor;
            return ReadNow(mix, cancellationToken);
        }))!;
    }

    public async Task<MixStandings> ReadNow(MixEnum mix, CancellationToken cancellationToken)
    {
        var readAt = dateTime.Now;
        if (!mix.HasPumbility())
            return await Standings(readAt, await FromLegacyScores(mix, cancellationToken),
                Array.Empty<MondayFigure>().ToLookup(f => f.UserId), new BoardsSoFar(0, 0), cancellationToken);

        return await Standings(readAt, await FromRatings(mix, cancellationToken),
            await mondays.GetFigures(mix, cancellationToken),
            CountedBoards.SoFar(await entries.GetFirstBoards(mix, cancellationToken), readAt), cancellationToken);
    }

    private async Task<MixStandings> Standings(DateTimeOffset readAt,
        IReadOnlyDictionary<Guid, PlayerFigures> figures, ILookup<Guid, MondayFigure> onMonday, BoardsSoFar soFar,
        CancellationToken cancellationToken)
    {
        var players = await users.GetUsers(figures.Keys, cancellationToken);
        return new MixStandings(readAt, players.Select(u => new RankedPlayer(u, figures[u.Id],
            onMonday[u.Id].ToDictionary(f => f.Board, f => f.Value))).ToArray(), soFar);
    }

    private async Task<IReadOnlyDictionary<Guid, PlayerFigures>> FromRatings(MixEnum mix,
        CancellationToken cancellationToken)
    {
        var kinds = NumbersOnBoards.Where(k => k.IsOn(mix)).ToArray();
        var counted = await numbers.GetNumbers(mix, kinds, cancellationToken);
        var perfectGameOnEachCoOp = PlayerFiguresOf.PerfectGameOnEach(mix,
            await charts.GetCoOpCharts(mix, cancellationToken));
        var rated = (await ratings.GetEveryonesStats(mix, cancellationToken))
            .ToDictionary(r => r.Ratings.UserId, r => PlayerFiguresOf.Ratings(mix, r.Ratings, r.Hardmode,
                counted[r.Ratings.UserId], perfectGameOnEachCoOp));
        return rated.Keys.Union(counted.Select(player => player.Key))
            .ToDictionary(id => id, id => rated.GetValueOrDefault(id) ?? PlayerFiguresOf.NumbersAlone(counted[id]));
    }

    private async Task<IReadOnlyDictionary<Guid, PlayerFigures>> FromLegacyScores(MixEnum mix,
        CancellationToken cancellationToken)
    {
        return (await scores.GetEveryonesLegacyTotals(mix, cancellationToken))
            .ToDictionary(t => t.UserId, PlayerFiguresOf.LegacyScores);
    }
}
