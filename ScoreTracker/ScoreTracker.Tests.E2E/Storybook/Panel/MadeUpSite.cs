using System.Collections.Concurrent;
using System.Globalization;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.E2E.Storybook.Search;
using ScoreTracker.Web;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Navigation;
using ScoreTracker.Web.Services.Search;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

public sealed record EndedSearch(string SentFrom, string Origin, string Sent);

public static class MadeUpSite
{
    public static ConcurrentQueue<EndedSearch> EndedSearches { get; } = new();

    public static IServiceCollection AddMadeUpSite(this IServiceCollection services)
    {
        return services.AddHttpContextAccessor().AddMemoryCache()
            .AddScoped<IMediator, MadeUpAnswers>()
            .AddScoped<ICurrentUserAccessor, WhoeverIsAsked>()
            .AddSingleton<IFeatureToggleReader, EverythingIsOn>()
            .AddSingleton<IStringLocalizer<App>>(new StringLocalizer<App>(new ResourceManagerStringLocalizerFactory(
                Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance)))
            .AddScoped<FeatureGate>().AddScoped<SearchFiles>().AddScoped<PanelModelFactory>();
    }

    public static void UseTheLanguageAskedFor(this WebApplication app)
    {
        app.Use((http, next) =>
        {
            if (http.Request.Query["language"] is [{ } language]) CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo(language);
            return next(http);
        });
    }

    public static void MapMadeUpSite(this WebApplication app)
    {
        app.MapGet("/Search/Songs/{mix}/{hash}", async (string mix, SearchFiles files) =>
            Results.Bytes((await files.Songs(MixOf(mix))).Content, "application/json"));
        app.MapGet("/Search/Destinations/{mix}/{language}/{hash}", async (string mix, string language, SearchFiles files) =>
            Results.Bytes((await files.Destinations(MixOf(mix), language)).Content, "application/json"));
        app.MapPost("/Search/People/{mix}", () => Results.Json(Array.Empty<object>())).DisableAntiforgery();
        app.MapPost("/Search/Ended", async (HttpRequest request) =>
        {
            using var body = new StreamReader(request.Body);
            EndedSearches.Enqueue(new EndedSearch(request.Headers.Referer.ToString(), request.Headers.Origin.ToString(), await body.ReadToEndAsync()));
        });
    }

    public static MixEnum MixOf(string? slug)
    {
        return ChartSlugs.TryParseMixSlug(slug, out var mix) ? mix : MixEnum.Phoenix2;
    }

    private sealed class EverythingIsOn : IFeatureToggleReader
    {
        public bool IsOnFor(FeatureToggle toggle, User? person)
        {
            return true;
        }
    }

    private sealed class WhoeverIsAsked(IHttpContextAccessor http) : ICurrentUserAccessor
    {
        private static readonly User PlayerOne = Player("11111111-1111-1111-1111-111111111111", "PlayerOne");
        private static readonly User PlayerSix = Player("66666666-6666-6666-6666-666666666666", "PlayerSix");

        private string Asked => $"{http.HttpContext!.Request.QueryString}{http.HttpContext.Request.Headers.Referer}";

        public bool IsLoggedIn => !Asked.Contains("visitor");

        public User User => Asked.Contains("playersix") ? PlayerSix : PlayerOne;

        public bool IsLoggedInAsAdmin => false;

        public Task SetCurrentUser(User user)
        {
            throw new NotSupportedException();
        }

        public void SetScopedUser(User user)
        {
            throw new NotSupportedException();
        }

        private static User Player(string id, string name)
        {
            return new User(Guid.Parse(id), Name.From(name), true, null, new Uri("https://piuimages.arroweclip.se/avatars/player.png"), null);
        }
    }

    private sealed class MadeUpAnswers : IMediator
    {
        private static readonly string[] Everybodys =
        {
            "World", "Brazil", "Canada", "Chile", "France", "Germany", "Indonesia", "Korea", "New Zealand", "Spain", "United States of America"
        };

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            object answer = request switch
            {
                GetChartsQuery charts => PhoenixTwoSongs.ChartsOn(charts.Mix),
                GetTranslatedSongNamesQuery => PhoenixTwoSongs.KoreanNames,
                GetPublicCommunitiesQuery => Everybodys.Select((name, at) => Community(name, 1000 - at)).ToArray(),
                GetMyCommunitiesQuery => new[]
                {
                    Community("Example Crew", 12), Community("World", 9000), Community("Canada", 80), Community("Sample Club", 3),
                    Community("United States of America", 700)
                },
                GetPlayerStatsQuery stats => new PlayerStatsRecord(stats.UserId, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 22.2, 22.8),
                _ => throw new NotSupportedException($"Nobody made up an answer to {request.GetType().Name}.")
            };
            return Task.FromResult((TResponse)answer);
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest
        {
            throw new NotSupportedException();
        }

        public Task<object?> Send(object request, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task Publish(object notification, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            throw new NotSupportedException();
        }

        private static CommunityOverviewRecord Community(string name, int members)
        {
            return new CommunityOverviewRecord(name, CommunityPrivacyType.Public, members, false, Guid.NewGuid());
        }
    }
}
