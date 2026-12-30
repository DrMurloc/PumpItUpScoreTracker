using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Storybook;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.CommunityMap;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

internal sealed class SampleCrews : MadeUpMediator
{
    public const string Crew = "Example Crew";
    public const string Stranger = "<img src=x onerror=window.strangers=1>";
    public const string WithSomebodyWhoMoved = "Another Crew";
    public const string Title = "[S] ADVANCED LV.7";
    public const int Others = 56;

    private const int DaysKept = 28;
    private const string PlayerOne = "PlayerOne";

    public static readonly DateTimeOffset Now = new(2026, 12, 22, 20, 0, 0, TimeSpan.Zero);
    public static readonly Chart Song = SampleCharts.Odin;

    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);
    private static readonly int Stats = Enum.GetValues<ActivityStat>().Length;

    private readonly List<User> _players = [];
    private readonly Dictionary<string, (CommunityPrivacyType Privacy, Guid[] Members)> _groups = [];
    private readonly List<(LatestSessionRecord Session, bool IsShown)> _sessions = [];

    private SampleCrews()
    {
        Lives("Peru", null, "NIGHTJAR", "PlayerFour");
        Lives("Spain", null, PlayerOne, Stranger);
        Lives("France", null, "PlayerTwo");
        Lives(Places.UnitedStates, "OR", "PlayerThree");
        Lives("Mongolia", null, "PlayerMoved");
        foreach (var place in new[] { "Peru", "Spain", "France", Places.UnitedStates, "Oregon", "Latin America", "Europe" })
            _groups[place] = (CommunityPrivacyType.Public, [.. _players.Where(player => player.LivesIn(Places.Named(place)!)).Select(player => player.Id)]);
        _groups["World"] = (CommunityPrivacyType.Public, [.. _players.Select(player => player.Id)]);
        _groups[Stranger] = (CommunityPrivacyType.PublicWithCode, [Who(Stranger), Who("NIGHTJAR")]);
        _groups[WithSomebodyWhoMoved] = (CommunityPrivacyType.Public, [Who("PlayerTwo"), Who("PlayerThree"), Who("PlayerMoved")]);
        _groups[Crew] = (CommunityPrivacyType.Public, [Who(PlayerOne), Who("PlayerTwo"), Who("PlayerThree"), Who(Stranger), Who("NIGHTJAR")]);
        Plays(PlayerOne, Now.AddHours(-30), 21, 1, true);
        Plays("PlayerTwo", Now.AddHours(-31), 4);
        Plays("PlayerThree", Now.AddHours(-32), 1);
        Plays(Stranger, Now.AddHours(-33), 2);
        Plays("PlayerMoved", Now.AddHours(-34), 3);
        Plays(PlayerOne, Now.AddDays(-13), 9);
    }

    public static SampleCrews Usual { get; } = new();

    public static SampleCrews Busy { get; } = Usual.WithMore();

    private User Reader => _players[0];

    public Task<CommunityAnswers?> ReadTheCrewAsync(IStringLocalizer<App> l) => CommunityAnswers.ReadAsync(Crew, MixEnum.Phoenix2, Reader, Now, this, l);

    public Task<MapAnswers> ReadTheMapAsync(IStringLocalizer<App> l) => MapAnswers.ReadAsync(MixEnum.Phoenix2, Reader, this, l);

    protected override object? AnswerTo(object request) => request switch
    {
        GetActivityEverywhereQuery => new ActivityEverywhereRecord(Today, _groups.Keys.Select(Tell).ToArray(), null),
        GetLatestSessionsQuery asked => _sessions.Where(each => each.IsShown && (asked.CommunityName is not { } name || _groups[name].Members.Contains(each.Session.Player.UserId))).Select(each => each.Session).OrderByDescending(session => session.At).ToArray(),
        GetCountriesQuery => Places.All.Where(place => place.IsCountry).Select(place => new CountryRecord(place.Name, new Uri(SamplePlayers.FlagOf(place.Name)))).ToArray(),
        GetPlayerStandingsQuery => new PlayerStandings([], null),
        GetUserByIdQuery => Reader,
        GetUsersByIdsQuery asked => _players.Where(player => asked.UserIds.Contains(player.Id)).ToArray(),
        GetChartsQuery => new[] { Song },
        GetCommunityQuery asked => new Community(asked.CommunityName, Who(PlayerOne), CommunityPrivacyType.Public, _groups[asked.CommunityName].Members.Select(member => new CommunityMember(member, member == Reader.Id ? CommunityRole.Admin : CommunityRole.Member, member == Reader.Id ? CommunityPermission.ManageUsers : CommunityPermission.None, null, Now.AddDays(-400))), [], new Dictionary<Guid, DateOnly?>(), false, CommunityPermission.None, null),
        GetCommunityLeaderboardQuery asked => _groups[asked.Community].Members.Select((member, at) => RowOf(_players.Single(player => player.Id == member), 18_000 - 10 * at)).ToArray(),
        GetCommunityPlayCountsQuery => new Dictionary<Guid, int>(),
        GetRankingAWeekAgoQuery => new Dictionary<PumbilityPool, IReadOnlyList<RankedAWeekAgoRecord>>(),
        _ => throw Nobody(request)
    };

    private static CommunityLeaderboardRecord RowOf(User player, double pumbility) => new(player.Name, true, player.ProfileImage, player.Id, 12_000, 22, 200, 0, 900_000, pumbility, 950_000, 20.5, 0, 960_000, 20.9, 0, 940_000, 20.1, 20.6, 21.25, 19.75);

    private SampleCrews WithMore()
    {
        var busy = new SampleCrews();
        var others = Enumerable.Range(1, Others).Select(at => $"Player{at:00}").ToArray();
        foreach (var name in others) busy._players.Add(Player(name));
        busy._groups[Crew] = (CommunityPrivacyType.Public, [.. _groups[Crew].Members.Where(member => member != Reader.Id).Select(member => busy.Who(_players.Single(player => player.Id == member).Name)), .. others.Select(busy.Who), busy.Reader.Id]);
        for (var ago = 3; ago < 16; ago++) busy.Plays("PlayerTwo", Now.Date.AddDays(-ago).AddHours(12), ago);
        busy.Plays("PlayerFour", Now.Date.AddDays(-20).AddHours(12), 6, isShown: false);
        busy._groups[Crew] = busy._groups[Crew] with { Members = [.. busy._groups[Crew].Members, busy.Who("PlayerFour")] };
        return busy;
    }

    private void Lives(string country, string? state, params string[] names)
    {
        foreach (var name in names) _players.Add(Player(name) with { Country = Name.From(country), State = state == null ? null : UsState.From(state) });
    }

    private static User Player(string name) => new(Guid.NewGuid(), Name.From(name), true, null, new Uri("https://piuimages.arroweclip.se/avatars/player.png"), null);

    private Guid Who(string name) => _players.Single(player => player.Name == name).Id;

    private void Plays(string name, DateTimeOffset at, int passes, int upscores = 0, bool wins = false, bool isShown = true)
    {
        var player = _players.Single(each => each.Name == name);
        _sessions.Add((new LatestSessionRecord(new SessionPlayerRecord(player.Id, player.Name, player.ProfileImage, true, player.Country, player.State, _groups.Where(group => group.Value.Members.Contains(player.Id)).Select(group => Name.From(group.Key)).ToArray()),
            at, DateOnly.FromDateTime(at.UtcDateTime), false, upscores, [1, wins ? 1 : 0, 0, passes, 0, 0],
            wins ? [new SignificantWin(WinKind.BigTitle, TitleName: Title), new SignificantWin(WinKind.TopPumbility, Song.Id, Song.Song.Name, "S20", Rank: 3, Score: 987_654)] : []), isShown));
    }

    private CommunityActivityRecord Tell(string name)
    {
        var (privacy, members) = _groups[name];
        var place = Places.Named(name);
        var theirs = _sessions.Select(each => each.Session).Where(session => members.Contains(session.Player.UserId)).ToArray();
        var homes = place != null ? [] : Places.All.Select(home => (home.Name, Many: _players.Count(player => members.Contains(player.Id) && player.LivesIn(home)))).Where(home => home.Many > 0).ToDictionary(home => home.Name, home => home.Many);
        return new CommunityActivityRecord(members.Length == 0 ? Guid.Empty : members[0], Name.From(name), place, privacy, new CountedPlayersRecord(members.Length, new ActivityRecord(Lately(theirs), Enumerable.Range(0, DaysKept).Select(ago => On(theirs, ago)).ToArray())),
            members.Length, 0, homes, theirs.Length == 0 ? null : theirs.Max(session => session.At), place == null && name != "World" && members.Contains(Reader.Id) ? CommunityRole.Member : null, false, null);
    }

    private static ActivityMoment Lately(LatestSessionRecord[] sessions)
    {
        var lately = sessions.Where(session => session.At > Now.AddDays(-7)).ToArray();
        return Counted(lately, stat => Players(lately.Where(session => session.Day == Today), stat), stat => Players(lately, stat) - Players(lately.Where(session => session.Day == Today), stat));
    }

    private static ActivityMoment On(LatestSessionRecord[] sessions, int ago)
    {
        var that = sessions.Where(session => session.Day == Today.AddDays(-ago)).ToArray();
        return Counted(that, stat => Players(that, stat), _ => 0);
    }

    private static ActivityMoment Counted(LatestSessionRecord[] sessions, Func<int, int> bright, Func<int, int> lit) => new(Enumerable.Range(0, Stats)
        .Select(stat => new ActivityCount(stat == (int)ActivityStat.Played ? Players(sessions, stat) : sessions.Sum(session => session.Sums[stat]), bright(stat), lit(stat))).ToArray());

    private static int Players(IEnumerable<LatestSessionRecord> sessions, int stat) => sessions.Where(session => session.Sums[stat] > 0).Select(session => session.Player.UserId).Distinct().Count();
}
