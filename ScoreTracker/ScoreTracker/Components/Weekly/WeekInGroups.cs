using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.Web.Components.Weekly;

public sealed class WeekInGroups
{
    public const string Everyone = "everyone";

    private const string CrowdKey = "who";
    private const string CommunityKey = "community";

    private static readonly IReadOnlyDictionary<WeekCrowd, string> Crowds = new Dictionary<WeekCrowd, string>
    {
        [WeekCrowd.Rivals] = "rivals", [WeekCrowd.Country] = "country", [WeekCrowd.Known] = "known"
    };

    private readonly WeekView _week;
    private readonly User? _reader;
    private readonly IReadOnlyDictionary<string, WeekGroup> _groups;
    private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, WeekBoard>> _boards;

    public WeekInGroups(WeekView week, User? reader, string? crowd, string? community, IStringLocalizer<App> L)
    {
        _week = week;
        _reader = reader;
        _groups = week.Groups.Select((group, at) => (Id: Crowds.GetValueOrDefault(group.Crowd, $"c{at}"), Group: group)).ToDictionary(each => each.Id, each => each.Group);
        _boards = _groups.ToDictionary(group => group.Key, group => WeekKeys.ById(week with
        {
            Boards = group.Value.Boards, Daily = week.Daily is { } today && group.Value.Daily is { } theirs ? today with { Board = theirs } : null
        }));
        Boards = WeekKeys.ById(week);
        Country = reader?.Country is { } home ? LeaderboardBoard.ShortNameOf(home) : null;
        var picked = _groups.Where(group => community == null ? IsCalled(Crowds.GetValueOrDefault(group.Value.Crowd), crowd) : IsCalled(group.Value.Community?.ToString(), community)).Select(group => group.Key).FirstOrDefault();
        All = new PlayerGroups([new PlayerGroup(Everyone, L["Everyone"]), .. _groups.Select(group => new PlayerGroup(group.Key, NameOf(group.Value, L)))], picked ?? Everyone);
    }

    public PlayerGroups All { get; }

    public IReadOnlyDictionary<string, WeekBoard> Boards { get; }

    public string? Country { get; }

    public bool HasSome => _groups.Count > 0;

    public WeekBoard BoardIn(string? group, string id) => (group == null ? Boards : _boards.GetValueOrDefault(group, Boards))[id];

    public PlayerMark MarkIn(string? group, WeekRow row)
    {
        if (_reader != null && row.UserId == _reader.Id) return PlayerMark.You;
        if (!_week.Known.TryGetValue(row.UserId, out var known)) return PlayerMark.None;
        var crowd = group == null ? null : _groups.GetValueOrDefault(group)?.Crowd;
        return (known.IsRival && crowd != WeekCrowd.Rivals, known.SharesACommunity && crowd != WeekCrowd.Community) switch
        {
            (true, true) => PlayerMark.Both,
            (true, false) => PlayerMark.Rival,
            (false, true) => PlayerMark.Community,
            _ => known is { IsRival: false, SharesACommunity: false } && crowd != WeekCrowd.Country ? PlayerMark.Country : PlayerMark.None
        };
    }

    public PlayerMark ClosestIn(string? group, string id)
    {
        var marks = BoardIn(group, id).Rows.Select(row => MarkIn(group, row)).ToHashSet();
        return marks.Overlaps([PlayerMark.Rival, PlayerMark.Both]) ? PlayerMark.Rival
            : marks.Contains(PlayerMark.Community) ? PlayerMark.Community
            : marks.Contains(PlayerMark.Country) ? PlayerMark.Country
            : PlayerMark.None;
    }

    public string? OpenOf(string? asked)
    {
        return WeekKeys.OpenOf(Boards, asked, null) ?? OpensIn(All.Picked) ?? WeekKeys.OpenOf(Boards, null, _week.OpensOn);
    }

    public string? OpensIn(string group)
    {
        if (!_groups.TryGetValue(group, out var theirs)) return null;
        return WeekKeys.OpenOf(_boards[group], null, theirs.OpensOn) ?? (theirs.Daily is { Rows.Count: > 0 } ? WeekKeys.Daily : null);
    }

    public string ChartsIn(string group, IStringLocalizer<App> L)
    {
        var theirs = _groups.GetValueOrDefault(group)?.Boards.Count(board => board.Rows.Count > 0) ?? 0;
        return theirs == 0 ? WeekWords.Charts(_week.Boards.Count, L) : WeekWords.ChartsOf(All.All.First(each => each.Id == group).Name, theirs, L);
    }

    public string AddressOf(string group)
    {
        var (crowd, community) = _groups.TryGetValue(group, out var theirs) ? (Crowds.GetValueOrDefault(theirs.Crowd), theirs.Community?.ToString()) : (null, null);
        return "/WeeklyCharts" + QueryString.Create(new[] { ("week", _week.FinishedOn?.ToString("yyyy-MM-dd")), (CrowdKey, crowd), (CommunityKey, community) }
            .Where(each => each.Item2 != null).Select(each => KeyValuePair.Create(each.Item1, each.Item2)));
    }

    public string ForTheScript(IStringLocalizer<App> L)
    {
        return JsonSerializer.Serialize(All.All.Select(group => new { id = group.Id, opens = OpensIn(group.Id), title = ChartsIn(group.Id, L) }));
    }

    private static bool IsCalled(string? name, string? asked) => name != null && name.Equals(asked?.Trim(), StringComparison.OrdinalIgnoreCase);

    private string NameOf(WeekGroup group, IStringLocalizer<App> L) => group.Crowd switch
    {
        WeekCrowd.Rivals => L["Rivals"],
        WeekCrowd.Known => L["People you know"],
        _ => group.Community?.ToString() ?? Country ?? ""
    };
}
