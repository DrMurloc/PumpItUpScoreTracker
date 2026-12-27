using ScoreTracker.Communities.Contracts;

namespace ScoreTracker.Web.Components.CommunityMap;

internal sealed class ShownSessions
{
    public const int LastSevenDays = -1;

    private const int Faces = 6;
    private const int Told = 24;

    private readonly Dictionary<Guid, int[]> _groups = [];
    private readonly Dictionary<Guid, int> _lately = [];
    private readonly Dictionary<(int Group, int When, ActivityStat Stat), HashSet<Guid>> _seen = [];
    private readonly HashSet<LatestSessionRecord> _shown = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<LatestSessionRecord> _told = new(ReferenceEqualityComparer.Instance);

    public ShownSessions(MapAnswers answers, IReadOnlyList<MapGroup> groups, DateTimeOffset now)
    {
        var aWeekAgo = now.AddDays(-7);
        var named = groups.Select((group, i) => (group, i)).Where(each => each.group.Community != null)
            .DistinctBy(each => each.group.Community!.Name).ToDictionary(each => each.group.Community!.Name, each => each.i);
        foreach (var session in answers.Latest)
        {
            var player = session.Player;
            if (!_groups.TryGetValue(player.UserId, out var isIn))
                _groups[player.UserId] = isIn = player.In.Where(named.ContainsKey).Select(name => named[name]).ToArray();
            var isLate = session.At > aWeekAgo;
            if (isLate) _lately[player.UserId] = SessionsLatelyOf(player) + 1;
            foreach (var stat in answers.Stats.Where(stat => session[stat] > 0))
            foreach (var group in isIn)
            {
                if (IsAmongTheFirst(Faces, session, group, answers.Today.DayNumber - session.Day.DayNumber, stat)) _shown.Add(session);
                if (!isLate) continue;
                var isAScope = groups[group].Kind == GroupKind.World || groups[group].Inside.Count > 0;
                if (!IsAmongTheFirst(isAScope ? Told : Faces, session, group, LastSevenDays, stat)) continue;
                _shown.Add(session);
                if (isAScope) _told.Add(session);
            }
        }

        Sessions = answers.Latest.Where(_shown.Contains).ToArray();
    }

    public IReadOnlyList<LatestSessionRecord> Sessions { get; }

    public bool IsTold(LatestSessionRecord session)
    {
        return _told.Contains(session);
    }

    public int[] GroupsOf(SessionPlayerRecord player)
    {
        return _groups[player.UserId];
    }

    public int SessionsLatelyOf(SessionPlayerRecord player)
    {
        return _lately.GetValueOrDefault(player.UserId);
    }

    public int SeenIn(int group, int when, ActivityStat stat)
    {
        return _seen.TryGetValue((group, when, stat), out var people) && people.Count > Faces ? people.Count : 0;
    }

    private bool IsAmongTheFirst(int many, LatestSessionRecord session, int group, int when, ActivityStat stat)
    {
        if (!_seen.TryGetValue((group, when, stat), out var people)) _seen[(group, when, stat)] = people = [];
        return people.Add(session.Player.UserId) && people.Count <= many;
    }
}
