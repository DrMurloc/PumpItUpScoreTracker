using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.WeeklyChallenge.Domain;

internal sealed class BestsFromBefore
{
    private const int MostOnAThinBoard = 3;

    public static readonly BestsFromBefore None = new(null, [], [], new Dictionary<Guid, int>());

    private readonly Guid? _reader;
    private readonly IReadOnlyDictionary<Guid, UserPhoenixScore> _yours;
    private readonly ILookup<Guid, UserPhoenixScore> _before;
    private readonly IReadOnlyDictionary<Guid, int> _playersBefore;

    private BestsFromBefore(Guid? reader, IEnumerable<UserPhoenixScore> yours, IEnumerable<UserPhoenixScore> before, IReadOnlyDictionary<Guid, int> playersBefore)
    {
        _reader = reader;
        _yours = yours.ToDictionary(best => best.ChartId);
        _before = before.OrderByDescending(best => best.Score).ThenBy(best => best.RecordedAt).ToLookup(best => best.ChartId);
        _playersBefore = playersBefore;
    }

    public static BestsFromBefore Of(Guid reader, ReadersGroups groups, DateTimeOffset weekBegan, IReadOnlyDictionary<Guid, Guid[]> playersOn, IReadOnlyCollection<UserPhoenixScore> passes, IReadOnlyDictionary<Guid, int> playersWithAScore)
    {
        var all = groups.All().ToArray();
        var before = playersOn.ToDictionary(chart => chart.Key, chart => WhoseBestsShow(chart.Value.ToHashSet()));
        return new BestsFromBefore(reader, passes.Where(best => best.UserId == reader), passes.Where(best => best.RecordedAt < weekBegan && before[best.ChartId](best.UserId)),
            playersOn.ToDictionary(chart => chart.Key, chart => playersWithAScore.GetValueOrDefault(chart.Key) - chart.Value.Length));

        Func<Guid, bool> WhoseBestsShow(HashSet<Guid> onIt)
        {
            var thinFor = all.Where(group => IsThin(onIt.Count(player => player == reader || group.Has(player)))).ToArray();
            var isThin = IsThin(onIt.Count) || thinFor.Length > 0;
            return player => !onIt.Contains(player) && (player == reader ? isThin : thinFor.Any(group => group.Has(player)));
        }
    }

    public WeekBoard Under(WeekBoard board, PlayersGroup? group, IReadOnlyDictionary<Guid, User> players, bool suitsYou)
    {
        if (_reader is not { } reader) return board;
        var before = !IsThin(board.Rows.Count) ? [] : _before[board.Chart.Id].Where(best => best.UserId == reader || group == null || group.Has(best.UserId)).Where(best => players.ContainsKey(best.UserId))
            .Select(best => new BestFromBefore(players[best.UserId], best.Score, best.RecordedAt!.Value)).ToArray();
        return board with
        {
            YourBest = board.Rows.All(row => row.UserId != reader) && _yours.TryGetValue(board.Chart.Id, out var yours) ? new BestStanding(yours.Score, 1 + board.Rows.Count(row => row.Score > yours.Score), suitsYou) : null,
            Before = before,
            PlayersBefore = board.Rows.Count > 0 || before.Length > 0 ? 0 : _playersBefore[board.Chart.Id]
        };
    }

    private static bool IsThin(int players) => players <= MostOnAThinBoard;
}
