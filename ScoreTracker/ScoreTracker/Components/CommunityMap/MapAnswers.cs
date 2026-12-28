using MediatR;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Components.CommunityMap;

public sealed record MapAnswers(MixEnum Mix, User? Reader, DateOnly Today, MapGroup World, IReadOnlyList<MapGroup> Places,
    IReadOnlyList<MapGroup> Communities, IReadOnlyList<LatestSessionRecord> Latest)
{
    private static readonly ActivityMoment NothingHappened =
        new(Enum.GetValues<ActivityStat>().Select(_ => new ActivityCount(0, 0, 0)).ToArray());

    internal static readonly CountedPlayersRecord Nobody =
        new(0, new ActivityRecord(NothingHappened, Enumerable.Repeat(NothingHappened, 28).ToArray()));

    public PlayerPlace? YourPlaceInWorld { get; init; }

    public IReadOnlyDictionary<Guid, Chart> Charts { get; init; } = new Dictionary<Guid, Chart>();

    public IReadOnlyDictionary<string, string> Flags { get; init; } = new Dictionary<string, string>();

    public HomeStep? Asks { get; } = HomeQuestion.Of(Reader);

    public string? YourHome { get; } = Reader?.State?.Name ?? Reader?.Country?.ToString();

    public IReadOnlyList<ActivityStat> Stats { get; } = StatsOf(Mix);

    public bool IsDark { get; } = Communities.Prepend(World)
        .All(group => group.Counted.Activity.Days.All(day => day[ActivityStat.Played] is { Bright: 0, Lit: 0 }));

    public IReadOnlyList<MapGroup> OnTheMap { get; } =
        Lying(Places.Where(place => place.Place is { Kind: PlaceKind.BigRegion } or { IsCountry: true, BigRegion: null }));

    public IEnumerable<MapGroup> Groups => Places
        .Concat(OnTheMap.SelectMany(place => place.Inside).Where(place => place.Kind == GroupKind.NotSet))
        .Concat(Communities).Prepend(World);

    public IReadOnlyList<MapGroup> Yours { get; } = Communities.Where(community => community.IsYourOwn)
        .OrderByDescending(community => community.Community!.LastPlayedAt)
        .Concat(Places.Where(place => place.IsYourHome && place.Kind == GroupKind.Country))
        .Concat(Places.Where(place => place.IsYourHome && place.Kind == GroupKind.State))
        .Concat(Places.Where(place => place.IsYourGuestPlace).OrderBy(place => place.Name)).ToArray();

    public BoardPlaceRecord? YourPlaceIn(MapGroup group)
    {
        return group.Kind != GroupKind.World
            ? group.Community?.YourPlace
            : YourPlaceInWorld is { Place: { } place, Players: var players }
                ? new BoardPlaceRecord(place, players)
                : null;
    }

    internal static IReadOnlyList<ActivityStat> StatsOf(MixEnum mix)
    {
        return mix.HasPumbility()
            ? Enum.GetValues<ActivityStat>()
            : [ActivityStat.Played, ActivityStat.Passes, ActivityStat.Folders];
    }

    public static async Task<MapAnswers> ReadAsync(MixEnum mix, User? reader, IMediator mediator,
        IStringLocalizer<App> l)
    {
        var activityRead = mediator.Send(new GetActivityEverywhereQuery(mix));
        var latestRead = mediator.Send(new GetLatestSessionsQuery(mix));
        var countriesRead = mediator.Send(new GetCountriesQuery());
        var standingsRead = reader == null ? null : mediator.Send(new GetPlayerStandingsQuery(mix, reader.Id));
        if (reader != null) reader = await mediator.Send(new GetUserByIdQuery(reader.Id)) ?? reader;

        var flags = (await countriesRead).ToDictionary(country => country.Name.ToString(), country => country.ImagePath.ToString());
        var activity = await activityRead;
        var known = activity.Communities.Select(Tell).DistinctBy(group => group.Key).ToArray();
        var groups = known.Concat(SharedKernel.Models.Places.All
            .Where(place => reader?.LivesIn(place) == true && known.All(group => group.Key != place.Name))
            .Select(place => Tell(NobodyIn(place.Name, place, CommunityPrivacyType.Public)))).ToArray();
        var notSet = MapGroup.WithYou(activity.NotSet ?? Nobody, HomeQuestion.Of(reader) == HomeStep.State);
        var latest = await latestRead;
        var board = mix.HasPumbility() ? LeaderboardKind.Pumbility : LeaderboardKind.NetScore;

        return new MapAnswers(mix, reader, activity.Today,
            groups.FirstOrDefault(group => group.Kind == GroupKind.World) ??
            new MapGroup(MapGroup.WorldKey, l["World"], GroupKind.World, Nobody),
            WithTheirInsides(groups.Where(group => group.IsPlace).ToArray(), notSet.Players > 0
                ? new MapGroup(MapGroup.NotSetKey, l["Not set"], GroupKind.NotSet, notSet)
                : null),
            groups.Where(group => group.Kind == GroupKind.Community).ToArray(), latest)
        {
            YourPlaceInWorld = standingsRead == null
                ? null
                : (await standingsRead).Boards.FirstOrDefault(place => place.Board == board),
            Charts = await ChartsOf(latest, mix, mediator),
            Flags = flags
        };

        MapGroup Tell(CommunityActivityRecord community)
        {
            return MapGroup.Of(community, l["World"], community.Place is { IsCountry: true } country ? flags.GetValueOrDefault(country.Name) : null, reader);
        }
    }

    internal static CommunityActivityRecord NobodyIn(Name name, Place? place, CommunityPrivacyType privacy)
    {
        return new CommunityActivityRecord(Guid.Empty, name, place, privacy, Nobody, 0, 0, new Dictionary<string, int>(), null, null, false, null);
    }

    private static IReadOnlyList<MapGroup> WithTheirInsides(IReadOnlyList<MapGroup> places, MapGroup? notSet)
    {
        return places.Select(place => place.Kind switch
        {
            GroupKind.BigRegion => place with { Inside = Lying(places.Where(inside => inside.Place!.BigRegion == place.Place!.Name)) },
            GroupKind.Country when place.Key == SharedKernel.Models.Places.UnitedStates => place with
            {
                Inside = Lying(places.Where(inside => inside.Kind == GroupKind.State))
                    .Concat(new[] { notSet }.OfType<MapGroup>()).ToArray()
            },
            _ => place
        }).ToArray();
    }

    private static IReadOnlyList<MapGroup> Lying(IEnumerable<MapGroup> places)
    {
        return places.Where(place => place.Counted.Players > 0).OrderByDescending(place => place.Counted.Players)
            .ThenBy(place => place.Name).ToArray();
    }

    internal static async Task<IReadOnlyDictionary<Guid, Chart>> ChartsOf(IEnumerable<LatestSessionRecord> latest, MixEnum mix,
        IMediator mediator)
    {
        var ids = latest.SelectMany(session => session.Wins).Select(win => win.ChartId).OfType<Guid>().Distinct().ToArray();
        return ids.Length == 0
            ? new Dictionary<Guid, Chart>()
            : (await mediator.Send(new GetChartsQuery(mix, ChartIds: ids))).ToDictionary(chart => chart.Id);
    }
}
