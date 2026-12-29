using MediatR;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.CommunityMap;

using WeekAgo = IReadOnlyDictionary<PumbilityPool, IReadOnlyList<RankedAWeekAgoRecord>>;

public sealed record CommunityAnswers(MixEnum Mix, User? Reader, DateTimeOffset Now, DateOnly Today, Community Community, MapGroup Group,
    IReadOnlyList<MapGroup> Others)
{
    private const int MostPlayedFrom = 8;
    private const int EnoughByThemselves = 9;
    private const int ShareThatCounts = 3;

    private WeekAgo _aWeekAgo = new Dictionary<PumbilityPool, IReadOnlyList<RankedAWeekAgoRecord>>();
    private WeekAgo? _aWeekAgoWithGuests;

    public IReadOnlyList<PlayerHere> Players { get; private init; } = [];

    public IReadOnlyList<PlayerHere> Banned { get; private init; } = [];

    public int Living { get; private init; }

    public IReadOnlyDictionary<Guid, Chart> Charts { get; private init; } = new Dictionary<Guid, Chart>();

    public required Task<IReadOnlyDictionary<Guid, int>> ChartsPlayed { get; init; }

    public IReadOnlyDictionary<Guid, double> CoOpCompletion { get; private set; } = new Dictionary<Guid, double>();

    public bool HasNetScore { get; } = Mix.UsesLegacyScoring();

    public IReadOnlyList<ActivityStat> Stats { get; } = MapAnswers.StatsOf(Mix);

    public string Name { get; } = Community.Place?.Name ?? Community.Name.ToString();

    public int Guests { get; } = Group.Community!.GuestsSeen;

    public bool IsQuiet { get; } = Group.Counted.Activity.Days.All(day => day[ActivityStat.Played].Sum == 0);

    public HomeStep? Asks { get; } = HomeQuestion.Of(Reader);

    public bool OnlyMembersSee => Living > 0 && Players.All(player => player.IsGuest);

    public bool IsYours => Reader != null && Community.MemberIds.Contains(Reader.Id);

    public MemberRights Rights => MemberRights.Of(Community, Reader);

    public CommunityRole? YourRole => Rights.Role;

    public IReadOnlyList<BoardKind> Boards { get; } = Mix.UsesLegacyScoring()
        ? [BoardKind.NetScore]
        : MixProfiles.For(Mix).ChartTypes.Contains(ChartType.CoOp)
            ? [BoardKind.Combined, BoardKind.Singles, BoardKind.Doubles, BoardKind.CoOp]
            : [BoardKind.Combined, BoardKind.Singles, BoardKind.Doubles];

    public static async Task<CommunityAnswers?> ReadAsync(string name, MixEnum mix, User? reader, DateTimeOffset now, IMediator mediator,
        IStringLocalizer<App> l)
    {
        if (await FindAsync(name, mediator) is not { } community) return null;
        var banned = MemberRights.Of(community, reader).Can(CommunityPermission.ManageUsers) ? community.BannedUserIds : [];
        var activityRead = mediator.Send(new GetActivityEverywhereQuery(mix));
        var peopleRead = mediator.Send(new GetUsersByIdsQuery(community.MemberIds.Union(banned).ToArray()));
        var boardRead = mediator.Send(new GetCommunityLeaderboardQuery(community.Name, mix));
        var chartsPlayed = mediator.Send(new GetCommunityPlayCountsQuery(community.Name, mix));
        var latestRead = mediator.Send(new GetLatestSessionsQuery(mix, community.Name));
        var weekAgoRead = mediator.Send(new GetRankingAWeekAgoQuery(mix, community.Name, false));
        var flags = (await mediator.Send(new GetCountriesQuery())).ToDictionary(country => country.Name.ToString(), country => country.ImagePath.ToString());
        if (reader != null) reader = await mediator.Send(new GetUserByIdQuery(reader.Id)) ?? reader;

        var activity = await activityRead;
        var groups = activity.Communities.Select(each => MapGroup.Of(each, l["World"],
            each.Place is { IsCountry: true } country ? flags.GetValueOrDefault(country.Name) : null, reader)).DistinctBy(group => group.Key).ToArray();
        var (board, latest) = ((await boardRead).DistinctBy(row => row.UserId).ToDictionary(row => row.UserId), await latestRead);
        var sessions = latest.ToLookup(session => session.Player.UserId);
        var isYours = reader != null && community.MemberIds.Contains(reader.Id);
        var people = (await peopleRead).ToLookup(user => banned.Contains(user.Id));

        return new CommunityAnswers(mix, reader, now, activity.Today, community,
            groups.FirstOrDefault(group => group.Community!.Name == community.Name) ?? MapGroup.Of(MapAnswers.NobodyIn(community.Name, community.Place, community.PrivacyType), l["World"], null, reader), groups)
        {
            ChartsPlayed = chartsPlayed,
            Living = people[false].Count(user => !IsAGuest(user)),
            Players = people[false].Where(user => user.IsPublic || isYours).Select(Tell).ToArray(),
            Banned = people[true].Where(user => user.IsPublic || isYours).Select(Tell).ToArray(),
            Charts = await MapAnswers.ChartsOf(latest, mix, mediator),
            _aWeekAgo = await weekAgoRead
        };

        bool IsAGuest(User user)
        {
            return community.Place is { } place && !user.LivesIn(place);
        }

        PlayerHere Tell(User user)
        {
            var played = sessions[user.Id].ToArray();
            var days = played.Select(session => activity.Today.DayNumber - session.Day.DayNumber).ToHashSet();
            return new PlayerHere(user, user.Id == reader?.Id, IsAGuest(user), user.Country?.ToString() is { } country ? flags.GetValueOrDefault(country) : null)
            {
                Row = board.GetValueOrDefault(user.Id), Sessions = played, DaysPlayed = days,
                Played = days.Contains(0) ? Light.Bright : played.Any(session => session.At > now.AddDays(-7)) ? Light.Lit : Light.Dim
            };
        }
    }

    public async Task ReadGuestsAsync(IMediator mediator)
    {
        _aWeekAgoWithGuests ??= await mediator.Send(new GetRankingAWeekAgoQuery(Mix, Community.Name, true));
    }

    public async Task ReadCoOpCompletionAsync(IMediator mediator)
    {
        if (CoOpCompletion.Count == 0) CoOpCompletion = await mediator.Send(new GetCommunityCoOpCompletionQuery(Community.Name, Mix));
    }

    public IReadOnlyList<RankedPlayer> Rank(BoardKind kind, bool withGuests)
    {
        var aWeekAgo = Pool(kind) is { } pool
            ? (withGuests ? _aWeekAgoWithGuests : _aWeekAgo)?.GetValueOrDefault(pool)?.ToDictionary(row => row.UserId)
            : null;
        return Players.Where(player => player.IsScored && (withGuests || !player.IsGuest))
            .OrderByDescending(player => RatingOf(player, kind)).ThenByDescending(player => player.Row!.Legacy?.TripleS)
            .ThenBy(player => player.User.Id)
            .Select((player, at) => new RankedPlayer(player, Mix)
            {
                Place = at + 1,
                Was = aWeekAgo?.GetValueOrDefault(player.User.Id)?.PlaceAWeekAgo,
                Rose = aWeekAgo?.GetValueOrDefault(player.User.Id)?.Rose ?? 0,
                Rating = RatingOf(player, kind),
                Title = LadderTitles.On(kind, Mix, player.Row!)
            }).ToArray();
    }

    public IReadOnlyList<(MapGroup Group, int Players)> PlayedFrom => Group switch
    {
        { Kind: GroupKind.BigRegion } => Others.Where(place => place.Place?.BigRegion == Group.Key).Select(place => (place, place.Community!.Seen))
            .Where(each => each.Seen > 0).OrderByDescending(each => each.Seen).ToArray(),
        { Key: Places.UnitedStates } => Others.Where(place => place.Kind == GroupKind.State).Select(place => (place, place.Community!.Seen))
            .Where(each => each.Seen > 0).OrderByDescending(each => each.Seen).ToArray(),
        { Kind: GroupKind.Community } => Others.Where(place => place.Kind == GroupKind.Country)
            .Select(place => (place, Seen: Group.Community!.SeenByPlace.GetValueOrDefault(place.Key)))
            .Where(each => each.Seen > 0).OrderByDescending(each => each.Seen).Take(MostPlayedFrom).ToArray(),
        _ => []
    };

    public IReadOnlyList<(MapGroup Group, int Players)> CommunitiesFromHere => !Group.IsPlace
        ? []
        : Others.Where(community => community.Kind == GroupKind.Community)
            .Select(community => (community, Seen: community.Community!.SeenByPlace.GetValueOrDefault(Group.Key)))
            .Where(each => each.Seen > EnoughByThemselves || (each.Seen > 1 && each.Seen * ShareThatCounts >= each.community.Community!.Seen))
            .OrderByDescending(each => each.Seen).Take(MostPlayedFrom).ToArray();

    public static async Task<Community?> FindAsync(string name, IMediator mediator)
    {
        foreach (var written in new[] { name, System.Web.HttpUtility.UrlDecode(name) }.Distinct().Where(each => !string.IsNullOrWhiteSpace(each)))
            try
            {
                return await mediator.Send(new GetCommunityQuery(written));
            }
            catch (CommunityNotFoundException)
            {
            }

        return null;
    }

    private static PumbilityPool? Pool(BoardKind kind)
    {
        return kind switch
        {
            BoardKind.Combined => PumbilityPool.Total,
            BoardKind.Singles => PumbilityPool.Singles,
            BoardKind.Doubles => PumbilityPool.Doubles,
            _ => null
        };
    }

    private static double RatingOf(PlayerHere player, BoardKind kind)
    {
        var row = player.Row!;
        return kind switch
        {
            BoardKind.Singles => row.SinglesRating,
            BoardKind.Doubles => row.DoublesRating,
            BoardKind.CoOp => row.CoOpRating,
            BoardKind.NetScore => row.Legacy?.NetScore ?? 0,
            _ => row.SkillRating
        };
    }
}
