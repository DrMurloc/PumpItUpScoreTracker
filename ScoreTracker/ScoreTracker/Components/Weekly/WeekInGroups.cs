using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.Web.Components.Weekly;

public sealed class WeekInGroups
{
    public const string Everyone = "everyone";
    public const string Latest = "latest";
    public const string Month = "month";

    private const string TabKey = "tab";
    private const string TypeKey = "type";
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
    private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, MonthBoard>> _month;
    private readonly IReadOnlyDictionary<string, HashSet<Guid>> _players;
    private readonly IReadOnlyDictionary<Name, Uri> _flags;

    public WeekInGroups(WeekView week, User? reader, string? crowd, string? community, string? ofTheMonth, IReadOnlyDictionary<Name, Uri> flags, IStringLocalizer<App> L)
    {
        _week = week;
        _reader = reader;
        _flags = flags;
        _groups = week.Groups.Select((group, at) => (Id: Crowds.GetValueOrDefault(group.Crowd, $"c{at}"), Group: group)).ToDictionary(each => each.Id, each => each.Group);
        _boards = _groups.ToDictionary(group => group.Key, group => WeekKeys.ById(week with
        {
            Boards = group.Value.Boards, Daily = week.Daily is { } today && group.Value.Daily is { } theirs ? today with { Board = theirs } : null
        }));
        _players = _groups.ToDictionary(group => group.Key, group => group.Value.Boards.SelectMany(board => board.Rows).Select(row => row.UserId).ToHashSet());
        Boards = WeekKeys.ById(week);
        _month = _groups.ToDictionary(group => group.Key, group => ById(group.Value.Month));
        BoardsOfTheMonth = ById(week.Month.Boards);
        OpenOfTheMonth = BoardsOfTheMonth.Keys.FirstOrDefault(id => IsCalled(id, ofTheMonth)) ?? MonthKeys.Combined;
        Country = reader?.Country is { } home ? LeaderboardBoard.ShortNameOf(home) : null;
        var picked = _groups.Where(group => community == null ? IsCalled(Crowds.GetValueOrDefault(group.Value.Crowd), crowd) : IsCalled(group.Value.Community?.ToString(), community)).Select(group => group.Key).FirstOrDefault();
        All = new PlayerGroups([new PlayerGroup(Everyone, L["Everyone"]), .. _groups.Select(group => new PlayerGroup(group.Key, NameOf(group.Value, L)))], picked ?? Everyone);
    }

    public PlayerGroups All { get; }

    public IReadOnlyDictionary<string, WeekBoard> Boards { get; }

    public IReadOnlyDictionary<string, MonthBoard> BoardsOfTheMonth { get; }

    public string OpenOfTheMonth { get; }

    public string? Country { get; }

    public bool HasSome => _groups.Count > 0;

    public IReadOnlyDictionary<string, int> SinceYesterday => _groups.ToDictionary(group => group.Key, group => group.Value.SinceYesterday);

    public WeekBoard BoardIn(string? group, string id) => (group == null ? Boards : _boards.GetValueOrDefault(group, Boards))[id];

    public MonthBoard MonthIn(string? group, string id) => (group == null ? BoardsOfTheMonth : _month.GetValueOrDefault(group, BoardsOfTheMonth))[id];

    public MonthRow? YoursIn(string? group, string id) => _reader == null ? null : MonthIn(group, id).Rows.FirstOrDefault(row => row.UserId == _reader.Id);

    public IReadOnlyDictionary<string, object>? OnlyWhere(Func<PlayerGroup?, bool> holds) => All.Each(holds).Single(each => each.Look).Whose;

    public PlayerMark MarkIn(string? group, Guid player)
    {
        if (player == _reader?.Id) return PlayerMark.You;
        if (!_week.Known.TryGetValue(player, out var known)) return PlayerMark.None;
        var crowd = group == null ? null : _groups.GetValueOrDefault(group)?.Crowd;
        return (known.IsRival && crowd != WeekCrowd.Rivals, known.SharesACommunity && crowd != WeekCrowd.Community) switch
        {
            (true, true) => PlayerMark.Both,
            (true, false) => PlayerMark.Rival,
            (false, true) => PlayerMark.Community,
            _ => known is { IsRival: false, SharesACommunity: false } && crowd != WeekCrowd.Country ? PlayerMark.Country : PlayerMark.None
        };
    }

    public IReadOnlyDictionary<string, PlayerMark> MarksOf(Guid player)
    {
        return All.All.Select(group => group.Id).Where(group => player == _reader?.Id || group == Everyone || _players[group].Contains(player)).ToDictionary(group => group, group => MarkIn(group, player));
    }

    public PlayerCard CardOf(User? player)
    {
        if (player == null) return new PlayerCard("") { HasLeft = true };
        var hasAPage = player.IsPublic || player.Id == _reader?.Id;
        return new PlayerCard(player.Name)
        {
            Picture = player.ProfileImage.ToString(),
            Country = player.Country is { } country ? LeaderboardBoard.ShortNameOf(country) : null,
            Flag = FlagOf(player.Country),
            IsPrivate = !hasAPage,
            Href = hasAPage ? $"/Player/{player.Id}" : null
        };
    }

    public string? FlagOf(Name? country) => country is { } home ? _flags.GetValueOrDefault(home)?.ToString() : null;

    public PlayerMark ClosestIn(string? group, string id)
    {
        var marks = BoardIn(group, id).Rows.Select(row => MarkIn(group, row.UserId)).ToHashSet();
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

    public string AddressOf(string group) => AddressOf(group, _week.FinishedOn, null);

    public string AddressOfTab(string? tab) => AddressOf(All.Picked, _week.FinishedOn, tab);

    public string AddressOfWeek(DateTimeOffset finishedOn) => AddressOf(All.Picked, finishedOn, null);

    public string AddressOfRow(Chart chart, Guid player)
    {
        var (id, board) = Boards.First(board => board.Key != WeekKeys.Daily && board.Value.Chart.Id == chart.Id);
        return $"/WeeklyCharts?chart={id}#{board.Rows.TakeWhile(row => row.UserId != player).Count()}";
    }

    public string? AddressOfBoard(Chart chart)
    {
        return Boards.Where(board => board.Key != WeekKeys.Daily && board.Value.Chart.Id == chart.Id).Select(board => QueryHelpers.AddQueryString(AddressOf(All.Picked), "chart", board.Key)).FirstOrDefault();
    }

    private string AddressOf(string group, DateTimeOffset? finishedOn, string? tab)
    {
        var ofTheMonth = tab == Month && OpenOfTheMonth != MonthKeys.Combined ? OpenOfTheMonth : null;
        var (crowd, community) = _groups.TryGetValue(group, out var theirs) ? (Crowds.GetValueOrDefault(theirs.Crowd), theirs.Community?.ToString()) : (null, null);
        return "/WeeklyCharts" + QueryString.Create(new[] { ("week", finishedOn?.ToString("yyyy-MM-dd")), (CrowdKey, crowd), (CommunityKey, community), (TabKey, tab), (TypeKey, ofTheMonth) }
            .Where(each => each.Item2 != null).Select(each => KeyValuePair.Create(each.Item1, each.Item2)));
    }

    public string ForTheScript(IStringLocalizer<App> L)
    {
        return JsonSerializer.Serialize(All.All.Select(group => new { id = group.Id, opens = OpensIn(group.Id), title = ChartsIn(group.Id, L) }));
    }

    private static IReadOnlyDictionary<string, MonthBoard> ById(IEnumerable<MonthBoard> boards) => boards.ToDictionary(board => MonthKeys.IdOf(board.Type));

    private static bool IsCalled(string? name, string? asked) => name != null && name.Equals(asked?.Trim(), StringComparison.OrdinalIgnoreCase);

    private string NameOf(WeekGroup group, IStringLocalizer<App> L) => group.Crowd switch
    {
        WeekCrowd.Rivals => L["Rivals"],
        WeekCrowd.Known => L["People you know"],
        _ => group.Community?.ToString() ?? Country ?? ""
    };
}
