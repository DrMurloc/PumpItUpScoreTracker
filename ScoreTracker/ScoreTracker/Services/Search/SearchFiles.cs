using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.Navigation;

namespace ScoreTracker.Web.Services.Search;

public sealed class SearchFiles(
    IMediator mediator,
    IStringLocalizer<App> texts,
    ICurrentUserAccessor currentUser,
    FeatureGate features,
    IMemoryCache cache)
{
    private static readonly TimeSpan AddressTtl = TimeSpan.FromMinutes(5);

    public async Task<SearchFile> Songs(MixEnum mix, CancellationToken cancellationToken = default)
    {
        var charts = await mediator.Send(new GetChartsQuery(mix, IncludeGhosts: true), cancellationToken);
        var koreanNames = await mediator.Send(new GetTranslatedSongNamesQuery("ko-KR"), cancellationToken);
        return SearchFile.Holding(SearchSong.From(charts, koreanNames));
    }

    public async Task<SearchFile> Destinations(MixEnum mix, string language,
        CancellationToken cancellationToken = default)
    {
        var viewer = new DestinationViewer(currentUser.IsLoggedIn, currentUser.IsLoggedIn, features.IsOn);
        var charts = await mediator.Send(new GetChartsQuery(mix, IncludeGhosts: true), cancellationToken);
        var communities = await mediator.Send(new GetPublicCommunitiesQuery(), cancellationToken);
        return SearchFile.Holding(new SearchDestinationsBuilder(texts, mix, language).Build(
            Navigation.Destinations.Offered(mix, viewer), viewer.IsSignedIn, charts,
            communities.Select(c => c.CommunityName.ToString())));
    }

    public Task<string> SongsAddress(MixEnum mix, CancellationToken cancellationToken = default)
    {
        return Address(CacheKeys.Mix("SearchSongsAddress", mix), async () =>
            $"/Search/Songs/{ChartSlugs.MixSlug(mix)}/{(await Songs(mix, cancellationToken)).Hash}");
    }

    public Task<string> DestinationsAddress(MixEnum mix, string language,
        CancellationToken cancellationToken = default)
    {
        var seen = string.Join(',', Enum.GetValues<FeatureToggle>().Where(features.IsOn));
        return Address(CacheKeys.Mix("SearchDestinationsAddress", mix, language, currentUser.IsLoggedIn, seen),
            async () => $"/Search/Destinations/{ChartSlugs.MixSlug(mix)}/{language}/" +
                        (await Destinations(mix, language, cancellationToken)).Hash);
    }

    private Task<string> Address(string key, Func<Task<string>> find)
    {
        return cache.GetOrCreateAsync(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = AddressTtl;
            return find();
        })!;
    }
}
