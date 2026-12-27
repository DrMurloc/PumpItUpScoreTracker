using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Contracts.Queries;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.Communities;

namespace ScoreTracker.Tests.Components;

public abstract class CommunityPageTestBase : ComponentTestBase
{
    protected const string Crew = "Example Crew";

    protected static readonly DateTimeOffset Now = new(2026, 12, 22, 20, 0, 0, TimeSpan.Zero);
    protected static readonly DateOnly Today = new(2026, 12, 22);

    private readonly List<User> _players = [];
    private readonly Dictionary<Guid, CommunityLeaderboardRecord> _rows = [];
    private readonly Dictionary<Guid, (double Total, double Singles, double Doubles)> _rose = [];
    private readonly List<LatestSessionRecord> _sessions = [];
    private readonly Dictionary<string, (CommunityPrivacyType Privacy, Guid Owner, List<CommunityMember> Members)> _communities = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ActivityRecord> _activity = [];
    private readonly Dictionary<string, Guid> _ids = new(StringComparer.OrdinalIgnoreCase);

    protected CommunityPageTestBase()
    {
        Toggles.Set(FeatureToggle.CommunityMap, FeatureState.Live);
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);
        JSInterop.SetupModule("./js/community-page.js").Mode = JSRuntimeMode.Loose;
        var accounts = new Mock<IUserRepository>();
        accounts.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _players.ToArray());
        Services.AddSingleton(accounts.Object);
        Services.AddSingleton(Mock.Of<IDateTimeOffsetAccessor>(clock => clock.Now == Now));
        UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(() => Mix);
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetCommunityQuery asked, CancellationToken _) => Read(asked.CommunityName));
        Mediator.Setup(m => m.Send(It.IsAny<GetUsersByIdsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetUsersByIdsQuery asked, CancellationToken _) => _players.Where(player => asked.UserIds.Contains(player.Id)).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityLeaderboardQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetCommunityLeaderboardQuery asked, CancellationToken _) => _communities[asked.Community].Members
                .Where(member => _rows.ContainsKey(member.UserId) && (Who(member.UserId).IsPublic || Read(asked.Community).MemberIds.Contains(Me))).Select(member => _rows[member.UserId]).SelectMany(Often).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityPlayCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _rows.Keys.ToDictionary(id => id, _ => 1_042));
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityCoOpCompletionQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _rows.Keys.ToDictionary(id => id, _ => .5));
        Mediator.Setup(m => m.Send(It.IsAny<GetLatestSessionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetLatestSessionsQuery asked, CancellationToken _) => _sessions.Where(session => Read(asked.CommunityName!.Value).MemberIds.Contains(session.Player.UserId))
                .OrderByDescending(session => session.At).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetRankingAWeekAgoQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetRankingAWeekAgoQuery asked, CancellationToken _) => AWeekAgo(asked));
        Mediator.Setup(m => m.Send(It.IsAny<GetActivityEverywhereQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new ActivityEverywhereRecord(Today, _communities.Keys.SelectMany(Often).Select(Tell).ToArray(), null));
        Mediator.Setup(m => m.Send(It.IsAny<GetCountriesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Places.All.Where(place => place.IsCountry)
                .Select(place => new CountryRecord(place.Name, new Uri($"https://example.invalid/{Uri.EscapeDataString(place.Name)}.png"))).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetChartsQuery asked, CancellationToken _) => Charts.Where(chart => asked.ChartIds == null || asked.ChartIds.Contains(chart.Id)).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunityRolesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _communities.Where(community => community.Value.Members.Any(member => member.UserId == Me))
                .Select(community => new MyCommunityRoleRecord(IdOf(community.Key), community.Key, Standing(community.Key).RoleOf(Me)!.Value, Standing(community.Key).PermissionsOf(Me))).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityCommentRestrictionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => Muted.Select(player => new CommentRestrictionRecord(player, null, Me, null, null, Now)).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetOpenCommentReportsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => Reports.ToArray());
    }

    protected HashSet<Guid> Muted { get; } = [];

    protected List<ReportedCommentRecord> Reports { get; } = [];

    protected Dictionary<Guid, DateOnly?> Links { get; } = [];

    protected CommunityPermission Defaults { get; set; }

    protected string? Language { get; set; }

    protected MixEnum Mix { get; set; } = MixEnum.Phoenix2;

    protected Guid Me { get; private set; }

    protected bool IsEverythingThereTwice { get; set; }

    protected List<Chart> Charts { get; } = [];

    protected Dictionary<string, int> Homes { get; } = [];

    protected Guid Player(string name, double pumbility = 0, bool isPublic = true, string? country = null, string? state = null, double singles = 0, double doubles = 0, double coOp = 0,
        LegacyScoreTotals? legacy = null, double rose = 0, Guid? withId = null)
    {
        var id = withId ?? Guid.NewGuid();
        _players.Add(new User(id, Name.From(name), isPublic, null, new Uri("https://example.invalid/face.png"), country == null ? (Name?)null : Name.From(country),
            State: state == null ? null : UsState.From(state)));
        if (legacy != null) _rows[id] = CommunityLeaderboardRecord.ForLegacy(name, isPublic, new Uri("https://example.invalid/face.png"), id, legacy with { UserId = id });
        else if (pumbility > 0)
            _rows[id] = new CommunityLeaderboardRecord(Name.From(name), isPublic, new Uri("https://example.invalid/face.png"), id, 12_000, 22, 200, coOp, 900_000, pumbility, 950_000, 20.5,
                singles, 960_000, 20.9, doubles, 940_000, 20.1, 20.6, 21.25, 19.75);
        if (rose > 0) _rose[id] = (rose, rose, rose);
        return id;
    }

    protected void SignIn(Guid player)
    {
        Me = player;
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Who(player));
    }

    protected void Community(string name, CommunityPrivacyType privacy = CommunityPrivacyType.Public, Guid? owner = null, IEnumerable<Guid>? banned = null, params Guid[] members)
    {
        _communities[name] = (privacy, owner ?? Guid.Empty, members.Select(member => new CommunityMember(member, CommunityRole.Member, CommunityPermission.None, null, Now.AddDays(-400)))
            .Concat((banned ?? []).Select(member => new CommunityMember(member, CommunityRole.Banned, CommunityPermission.None, null, null))).ToList());
    }

    protected void Join(string name, Guid player, CommunityRole role = CommunityRole.Member, DateTimeOffset? at = null, CommunityPermission permissions = CommunityPermission.None)
    {
        _communities[name].Members.RemoveAll(member => member.UserId == player);
        _communities[name].Members.Add(new CommunityMember(player, role, permissions, null, at ?? Now));
    }

    protected void Take(string name, Guid player)
    {
        _communities[name].Members.RemoveAll(member => member.UserId == player);
    }

    protected Guid IdOf(string community)
    {
        return _ids.TryGetValue(community, out var id) ? id : _ids[community] = Guid.NewGuid();
    }

    protected void Played(string community, double played = 1, double titles = 0, double pumbility = 0, double passes = 0, int today = 0)
    {
        var week = new ActivityMoment(new[] { played, titles, pumbility, passes, 0, 0 }.Select((sum, stat) => new ActivityCount(sum, stat == 0 ? today : 0, sum > 0 ? 1 : 0)).ToArray());
        var nothing = new ActivityMoment(Enumerable.Repeat(new ActivityCount(0, 0, 0), 6).ToArray());
        _activity[community] = new ActivityRecord(week, Enumerable.Repeat(week, 1).Concat(Enumerable.Repeat(nothing, 27)).ToArray());
    }

    protected void PlayedOn(string community, int daysAgo, double played = 1, double titles = 0)
    {
        var that = new ActivityMoment(new[] { played, titles, 0, 0, 0, 0 }.Select(sum => new ActivityCount(sum, sum > 0 ? 1 : 0, 0)).ToArray());
        _activity[community] = new ActivityRecord(Nothing, Enumerable.Range(0, 28).Select(ago => ago == daysAgo ? that : Nothing).ToArray());
    }

    protected void Session(Guid player, DateTimeOffset at, int passes = 3, int upscores = 0, int titles = 0, double pumbility = 0, bool isFirst = false, bool isAGuest = false, params SignificantWin[] wins)
    {
        var who = Who(player);
        _sessions.Add(new LatestSessionRecord(new SessionPlayerRecord(player, who.Name, who.ProfileImage, who.IsPublic, who.Country, who.State, isAGuest ? [] : [Name.From("Here")]), at,
            DateOnly.FromDateTime(at.UtcDateTime), isFirst, upscores, [1, titles, pumbility, passes, 0, 0], wins));
    }

    protected IRenderedComponent<CommunityLeaderboard> Open(string community = Crew, string more = "")
    {
        return OpenAt($"/Community/Leaderboard?CommunityName={Uri.EscapeDataString(community)}{more}");
    }

    protected IRenderedComponent<CommunityLeaderboard> OpenAt(string address)
    {
        Services.GetRequiredService<Bunit.TestDoubles.FakeNavigationManager>().NavigateTo(address);
        this.RenderInteractive();
        return RenderComponent<CommunityLeaderboard>();
    }

    protected IRenderedComponent<CommunityMembers> OpenMembers(string community = Crew)
    {
        return OpenMembersAt($"/Community/Members?CommunityName={Uri.EscapeDataString(community)}");
    }

    protected IRenderedComponent<CommunityMembers> OpenMembersAt(string address)
    {
        Services.GetRequiredService<Bunit.TestDoubles.FakeNavigationManager>().NavigateTo(address);
        this.RenderInteractive();
        return RenderComponent<CommunityMembers>();
    }

    protected string Said() => string.Join(" ", JSInterop.Invocations["PIU.toast"].SelectMany(call => call.Arguments.OfType<object>()).Select(argument => argument.ToString()));

    protected static string Words(IElement? element) => string.Join(" ", (element?.TextContent ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    protected static IReadOnlyList<IElement> Rows(IRenderedFragment page) => page.FindAll(".piu-board > .row:not(.pinned)");

    protected static string[] Ranked(IRenderedFragment page) => Rows(page).Select(row => row.QuerySelector(".piu-player > .name")!.TextContent).ToArray();

    protected static IElement RowOf(IRenderedFragment page, string player) => Rows(page).Single(row => row.QuerySelector(".piu-player > .name")!.TextContent == player);

    protected static string[] Heads(IRenderedFragment page) => page.FindAll(".piu-board > .head > .cell").Select(Words).ToArray();

    protected static string[] Cells(IElement row) => row.Children.Where(cell => cell.ClassList.Contains("cell")).Select(cell =>
    {
        var said = (IElement)cell.Clone();
        foreach (var drawn in said.QuerySelectorAll("svg")) drawn.Remove();
        return Words(said);
    }).ToArray();

    protected static JsonElement Numbers(IRenderedFragment page) => JsonDocument.Parse(page.Find("[data-cm-numbers]").GetAttribute("data-cm-numbers")!).RootElement;

    private IEnumerable<T> Often<T>(T one) => Enumerable.Repeat(one, IsEverythingThereTwice ? 2 : 1);

    protected User Who(Guid player) => _players.Single(user => user.Id == player);

    protected Community Standing(string name)
    {
        var found = _communities[name];
        var real = _communities.Keys.Single(key => key.Equals(name, StringComparison.OrdinalIgnoreCase));
        return new Community(Name.From(real), found.Owner, found.Privacy, found.Members, [], new Dictionary<Guid, DateOnly?>(Links), IsAPlace(real), Defaults, Language);
    }

    private Community Read(Name name)
    {
        if (!_communities.ContainsKey(name)) throw new CommunityNotFoundException();
        var community = Standing(name);
        if (community.PrivacyType == CommunityPrivacyType.Private && !community.MemberIds.Contains(Me)) throw new CommunityNotFoundException();
        return community;
    }

    private static bool IsAPlace(string name) => Places.Named(name.Replace(" (Region)", "")) != null;

    private CommunityActivityRecord Tell(string name)
    {
        var (privacy, _, members) = _communities[name];
        var place = Places.Of(name, IsAPlace(name));
        var people = members.Where(member => member.Role != CommunityRole.Banned).Select(member => Who(member.UserId)).ToArray();
        var living = people.Where(user => place == null || user.LivesIn(place)).ToArray();
        var isIn = people.Any(user => user.Id == Me);
        var seen = people.Where(user => user.IsPublic || isIn).ToArray();
        return new CommunityActivityRecord(IsEverythingThereTwice ? Guid.NewGuid() : IdOf(name), name, place, privacy, new CountedPlayersRecord(living.Length, _activity.GetValueOrDefault(name) ?? new ActivityRecord(Nothing, Enumerable.Repeat(Nothing, 28).ToArray())),
            seen.Count(living.Contains), place == null ? 0 : seen.Count(user => !living.Contains(user)), place == null ? Homes : new Dictionary<string, int>(), null,
            isIn ? Standing(name).RoleOf(Me) : null, place != null && isIn && living.All(user => user.Id != Me), null);
    }

    private static ActivityMoment Nothing => new(Enumerable.Repeat(new ActivityCount(0, 0, 0), 6).ToArray());

    private IReadOnlyDictionary<PumbilityPool, IReadOnlyList<RankedAWeekAgoRecord>> AWeekAgo(GetRankingAWeekAgoQuery asked)
    {
        var pools = asked.Mix.UsesPhoenix2Pumbility() ? new[] { PumbilityPool.Total, PumbilityPool.Singles, PumbilityPool.Doubles } : asked.Mix.HasPumbility() ? [PumbilityPool.Total] : [];
        var community = Read(asked.CommunityName);
        var ranked = community.MemberIds.Where(_rows.ContainsKey).Where(id => Who(id).IsPublic || community.MemberIds.Contains(Me))
            .Where(id => asked.WithGuests || community.Place is not { } place || Who(id).LivesIn(place)).ToArray();
        return pools.ToDictionary(pool => pool, IReadOnlyList<RankedAWeekAgoRecord> (pool) =>
        {
            double Of(Guid id) => pool switch { PumbilityPool.Singles => _rows[id].SinglesRating, PumbilityPool.Doubles => _rows[id].DoublesRating, _ => _rows[id].SkillRating };
            double Rose(Guid id) => pool switch { PumbilityPool.Singles => _rose.GetValueOrDefault(id).Singles, PumbilityPool.Doubles => _rose.GetValueOrDefault(id).Doubles, _ => _rose.GetValueOrDefault(id).Total };
            var now = ranked.OrderByDescending(Of).ThenBy(id => id).ToList();
            var then = now.OrderByDescending(id => Of(id) - Rose(id)).ToList();
            return now.Select((id, at) => new RankedAWeekAgoRecord(id, at + 1, then.IndexOf(id) + 1, Rose(id))).ToArray();
        });
    }
}
