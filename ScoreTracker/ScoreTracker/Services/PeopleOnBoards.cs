using MediatR;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services;

public sealed record ReadersCommunities(IReadOnlyDictionary<Guid, Name> ById)
{
    public static ReadersCommunities None { get; } = new(new Dictionary<Guid, Name>());

    public IReadOnlyList<Name> Clubs { get; init; } = Array.Empty<Name>();

    public IReadOnlySet<Name> Places { get; init; } = new HashSet<Name>();

    public IReadOnlySet<Name> Regions { get; init; } = new HashSet<Name>();

    public IReadOnlySet<Guid> Clubmates { get; init; } = new HashSet<Guid>();
}

public sealed class PeopleOnBoards(IMediator mediator, ICurrentUserAccessor currentUser, IUserReader users,
    FeatureGate features)
{
    public const string WorldCommunity = "World";

    private readonly Dictionary<Name, Uri?> _flags = new();
    private readonly Dictionary<Guid, User?> _met = new();
    private readonly Dictionary<MixEnum, Task<IReadOnlyList<RivalSubject>>> _rivals = new();
    private Task<ReadersCommunities>? _communities;
    private Task<User?>? _reader;

    public Task<User?> ReaderAsync()
    {
        return _reader = StandsOr(_reader, () => users.GetUser(currentUser.User.Id));
    }

    public Task<ReadersCommunities> CommunitiesAsync()
    {
        return _communities = StandsOr(_communities, ReadCommunitiesAsync);
    }

    public Task<IReadOnlyList<RivalSubject>> RivalsAsync(MixEnum mix)
    {
        return _rivals[mix] = StandsOr(_rivals.GetValueOrDefault(mix), () => ReadRivalsAsync(mix));
    }

    public User? this[Guid player] => _met.GetValueOrDefault(player);

    public Uri? FlagOf(User player)
    {
        return player.Country is { } country ? _flags.GetValueOrDefault(country) : null;
    }

    public async Task MeetAsync(IEnumerable<Guid> players)
    {
        var strangers = players.Where(player => player != Guid.Empty && !_met.ContainsKey(player)).Distinct().ToArray();
        if (strangers.Length == 0) return;
        var met = (await users.GetUsers(strangers)).ToDictionary(player => player.Id);
        foreach (var stranger in strangers) _met[stranger] = met.GetValueOrDefault(stranger);
        var countries = met.Values.Select(player => player.Country).OfType<Name>()
            .Where(country => !_flags.ContainsKey(country)).Distinct().ToArray();
        if (countries.Length == 0) return;
        foreach (var (country, flag) in await mediator.Send(new GetCountryImagesQuery(countries)))
            _flags[country] = flag;
    }

    private async Task<ReadersCommunities> ReadCommunitiesAsync()
    {
        if (!currentUser.IsLoggedIn) return ReadersCommunities.None;
        var communities = (await mediator.Send(new GetMyCommunitiesQuery())).ToArray();
        var clubs = communities
            .Where(c => !c.IsRegional && c.CommunityName != WorldCommunity)
            .Select(c => c.CommunityName).ToArray();
        var countries = communities.Where(c => c.IsRegional && !c.IsBigRegionOrState);
        if (features.IsOn(FeatureToggle.CommunityMap))
        {
            var home = (await ReaderAsync())?.Country;
            countries = countries.Where(c => c.CommunityName == home);
        }

        var regions = countries.Select(c => c.CommunityName).ToHashSet();
        var members = await Task.WhenAll(clubs.Select(club => mediator.Send(new GetCommunityMembersQuery(club))));
        return new ReadersCommunities(communities.ToDictionary(c => c.CommunityId, c => c.CommunityName))
        {
            Clubs = clubs,
            Places = communities.Where(c => c.IsRegional).Select(c => c.CommunityName).ToHashSet(),
            Regions = regions,
            Clubmates = members.SelectMany(each => each).ToHashSet()
        };
    }

    private async Task<IReadOnlyList<RivalSubject>> ReadRivalsAsync(MixEnum mix)
    {
        return currentUser.IsLoggedIn
            ? await mediator.Send(new GetMyRivalsQuery(mix)) ?? Array.Empty<RivalSubject>()
            : Array.Empty<RivalSubject>();
    }

    private static Task<T> StandsOr<T>(Task<T>? asked, Func<Task<T>> ask)
    {
        return asked is null or { IsFaulted: true } or { IsCanceled: true } ? ask() : asked;
    }
}
