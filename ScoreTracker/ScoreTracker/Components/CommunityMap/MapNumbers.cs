using System.Globalization;
using System.Text.Json;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.CommunityMap;

public sealed record MapTurn(int Number, string? To);

public sealed record MapNumbers(string Json, IReadOnlyList<SignificantWin> Lines)
{
    private static readonly ActivityStat[] StatsWithLines =
        [ActivityStat.Played, ActivityStat.Titles, ActivityStat.Folders, ActivityStat.Levels];

    public static MapNumbers Of(MapAnswers answers, MapTurn turn, DateTimeOffset now)
    {
        var groups = answers.Groups.ToArray();
        var at = groups.Select((group, i) => (group.Key, i)).ToDictionary(each => each.Key, each => each.i);
        var parents = groups.SelectMany(group => group.Inside.Select(inside => (inside.Key, Parent: group.Key)))
            .ToDictionary(inside => inside.Key, inside => inside.Parent);
        var shown = new ShownSessions(answers, groups, now);
        var players = shown.Sessions.Select(session => session.Player).DistinctBy(player => player.UserId).ToArray();
        var by = players.Select((player, i) => (player.UserId, i)).ToDictionary(player => player.UserId, player => player.i);
        var lines = new List<SignificantWin>();

        return new MapNumbers(JsonSerializer.Serialize(new
        {
            Culture = CultureInfo.CurrentCulture.Name,
            Now = now.ToUnixTimeSeconds(),
            Today = answers.Today.DayNumber - DateOnly.FromDateTime(DateTime.UnixEpoch).DayNumber,
            You = players.FirstOrDefault(player => player.UserId == answers.Reader?.Id) is { } you ? by[you.UserId] : -1,
            Turn = turn,
            Stats = answers.Stats.Select(stat => stat.ToString()),
            Groups = groups.Select((group, i) => new
            {
                group.Key,
                group.Name,
                Kind = group.Kind.ToString(),
                Parent = parents.GetValueOrDefault(group.Key, ""),
                Inside = group.Inside.Count == 0 ? null : group.Inside.Select(inside => inside.Key),
                IsYours = group.IsYourOwn,
                Members = group.Counted.Players,
                Last = group.Community?.LastPlayedAt?.ToUnixTimeSeconds(),
                Homes = group.Kind == GroupKind.Community ? HomesOf(group.Community!) : null,
                Now = Cells(i, ShownSessions.LastSevenDays, group.Counted.Activity.LastSevenDays),
                Days = group.Counted.Activity.Days.Select((day, ago) => Cells(i, ago, day))
            }),
            People = players.Select(player => new object?[]
            {
                player.Name.ToString(), player.ProfileImage.ToString(),
                player.IsPublic || player.UserId == answers.Reader?.Id ? player.UserId : null,
                PlaceAt(player.Country?.ToString()), PlaceAt(player.State?.Name), shown.GroupsOf(player), shown.SessionsLatelyOf(player)
            }),
            Sessions = shown.Sessions.Select(session => new object?[]
            {
                by[session.Player.UserId], session.At.ToUnixTimeSeconds(), session.IsFirst ? null : session.Upscores,
                answers.Stats.Select(stat => Sum(stat, session[stat])), shown.IsTold(session) ? LinesOf(session) : null
            })
        }, JsonSerializerOptions.Web), lines);

        int? PlaceAt(string? name)
        {
            return name != null && at.TryGetValue(name, out var i) ? i : null;
        }

        object Cells(int group, int when, ActivityMoment moment)
        {
            var cells = answers.Stats.Select(stat => moment[stat] is var count && count is { Bright: 0, Lit: 0 }
                ? (object)0
                : WithoutItsEnd(Math.Round(count.Sum, count.Sum < 10 ? 2 : 0), count.Bright, count.Lit, shown.SeenIn(group, when, stat),
                    stat == ActivityStat.Pumbility && count.Sum > 0 ? PumbilityFormat.Gain(count.Sum) : 0)).ToArray();
            return cells.All(cell => cell is 0) ? 0 : cells;
        }

        Dictionary<string, int> LinesOf(LatestSessionRecord session)
        {
            return StatsWithLines.Select(stat => (stat, win: BestFor(session, stat))).Where(line => line.win != null)
                .ToDictionary(line => line.stat.ToString(), line => LineOf(line.win!));
        }

        int LineOf(SignificantWin win)
        {
            var known = lines.IndexOf(win);
            if (known >= 0) return known;
            lines.Add(win);
            return lines.Count - 1;
        }
    }

    public static IReadOnlyDictionary<string, int> HomesOf(CommunityActivityRecord community)
    {
        var homes = new Dictionary<string, int>(community.SeenByPlace);
        var withoutAState = homes.GetValueOrDefault(Places.UnitedStates) -
                            Places.States.Sum(state => homes.GetValueOrDefault(state.Name));
        if (withoutAState > 0) homes[MapGroup.NotSetKey] = withoutAState;
        return homes;
    }

    private static SignificantWin? BestFor(LatestSessionRecord session, ActivityStat stat)
    {
        var wins = session.Wins.Where(win => win.Tells(stat));
        return stat == ActivityStat.Played ? wins.MaxBy(win => win.ChartId != null) : wins.FirstOrDefault();
    }

    private static object WithoutItsEnd(params object[] cell)
    {
        return cell[..(Array.FindLastIndex(cell, each => each is not 0) + 1)];
    }

    private static object Sum(ActivityStat stat, double sum)
    {
        return stat == ActivityStat.Pumbility && sum > 0 ? PumbilityFormat.Gain(sum) : sum;
    }
}
