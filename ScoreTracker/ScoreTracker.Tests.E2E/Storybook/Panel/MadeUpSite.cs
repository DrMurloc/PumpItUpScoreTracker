using System.Collections.Concurrent;
using System.Globalization;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MudBlazor.Services;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Storybook;
using ScoreTracker.Tests.E2E.Storybook.Search;
using ScoreTracker.Tests.E2E.Storybook.Site;
using ScoreTracker.Web;
using ScoreTracker.Web.Accessors;
using ScoreTracker.Web.Components.ChartList;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using ScoreTracker.Web.Services.Navigation;
using ScoreTracker.Web.Services.Search;
using ScoreTracker.Web.Services.Theming;
using ScoreTracker.Web.Services.UiNotifications;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Commands;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

public sealed record EndedSearch(string SentFrom, string Origin, string Sent);

public static class MadeUpSite
{
    public static ConcurrentQueue<EndedSearch> EndedSearches { get; } = new();

    public static UiNotificationHub Hub { get; } = new();

    public static ConcurrentQueue<string> Logins { get; } = new();

    public static IServiceCollection AddMadeUpSite(this IServiceCollection services)
    {
        return services.AddHttpContextAccessor().AddMemoryCache()
            .AddScoped<IMediator, MadeUpAnswers>()
            .AddScoped<ICurrentUserAccessor, WhoeverIsAsked>()
            .AddSingleton<IFeatureToggleReader, EverythingIsOn>().AddSingleton<IUserReader, NobodyIsLookedUp>()
            .AddSingleton<IStringLocalizer<App>>(new StringLocalizer<App>(new ResourceManagerStringLocalizerFactory(
                Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance)))
            .AddScoped<IHardmodeChartReader, WhatGlowsInTheSamples>().AddScoped<DifficultyGlow>().AddScoped<ScoreColorPreferences>().AddTransient<ChartOpening>().AddTransient<ChartStats>()
            .AddCascadingValue<IBubbleGlows>(services => services.GetRequiredService<DifficultyGlow>())
            .AddScoped<FeatureGate>().AddScoped<SearchFiles>().AddSingleton<IDateTimeOffsetAccessor, DateTimeOffsetAccessor>().AddSingleton<AdminNews>().AddScoped<PanelModelFactory>()
            .AddSingleton<OpenedLists>().AddScoped<ChartListAddressReader>().AddScoped<ShellContext>()
            .AddSingleton<IUiNotificationHub>(Hub).AddScoped<IUiSettingsAccessor, SettingsOfPlayerOne>()
            .AddScoped<IImportCredentialClientStore, ImportCredentialClientStore>().AddScoped<BrokenScorePreference>().AddTransient<ScoreImport>().AddScoped<PageDockService>().AddMudServices();
    }

    public static void UseTheLanguageAskedFor(this WebApplication app)
    {
        app.Use((http, next) =>
        {
            var isTheConnection = http.Request.Path.StartsWithSegments("/_blazor");
            var language = isTheConnection ? http.Request.Cookies["language"] : (string?)http.Request.Query["language"];
            if (http.Request.Query.ContainsKey("connects")) http.Response.Cookies.Append("language", language ?? "en-US");
            if (language != null) CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo(language);
            return next(http);
        });
    }

    public static void MapMadeUpSite(this WebApplication app)
    {
        app.MapGet("/Search/Songs/{mix}/{hash}", async (string mix, SearchFiles files) =>
            Results.Bytes((await files.Songs(MixOf(mix))).Content, "application/json"));
        app.MapGet("/Search/Elsewhere/{mix}", async (string mix, SearchFiles files) =>
            Results.Bytes((await files.Elsewhere(MixOf(mix))).Content, "application/json"));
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

    private sealed class NobodyIsLookedUp : IUserReader
    {
        public Task<User?> GetUser(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult<User?>(null);

        public Task<IEnumerable<User>> GetUsers(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<User>>([]);

        public Task<IReadOnlyList<User>> GetUsersAndPublicOnesFrom(Name country, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<User>>([]);

        public Task<IReadOnlyList<Guid>> GetPublicUserIds(IReadOnlyCollection<Guid> among, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Guid>>([]);

        public Task<IReadOnlyList<Guid>> GetPublicUserIdsFrom(Name country, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Guid>>([]);

        public Task<IReadOnlyList<User>> GetPublicUsersWithGameTag(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<User>>([]);

        public Task<IReadOnlyList<User>> GetUsersByGameTags(IReadOnlyCollection<string> gameTags, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<User>>([]);

        public Task<IReadOnlyDictionary<Guid, string>> GetExternalLogins(IEnumerable<Guid> userIds, string loginProviderName, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyDictionary<Guid, string>>(new Dictionary<Guid, string>());

        public Task<IReadOnlyDictionary<Guid, string>> GetUiSetting(string setting, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyDictionary<Guid, string>>(new Dictionary<Guid, string>());
    }

    private sealed class WhatGlowsInTheSamples : IHardmodeChartReader
    {
        public Task<IReadOnlyList<HardmodeChartEntry>> GetQualifyingCharts(MixEnum mix, CancellationToken cancellationToken = default) => Listed(SampleGlows.All.Rare);

        public Task<IReadOnlyList<HardmodeChartEntry>> GetMostHeldCharts(MixEnum mix, CancellationToken cancellationToken = default) => Listed(SampleGlows.All.Held);

        private static Task<IReadOnlyList<HardmodeChartEntry>> Listed(IEnumerable<Guid> charts) => Task.FromResult<IReadOnlyList<HardmodeChartEntry>>(charts.Select(chart => new HardmodeChartEntry(chart, ChartType.Single, 20, 0, 0, 0, 0)).ToArray());
    }

    private sealed class EverythingIsOn(IHttpContextAccessor http) : IFeatureToggleReader
    {
        public bool IsOnFor(FeatureToggle toggle, User? person)
        {
            return toggle != FeatureToggle.EveryMix || http.HttpContext?.Request.Query.ContainsKey("onemix") != true;
        }
    }

    private sealed class SettingsOfPlayerOne(IHttpContextAccessor http) : IUiSettingsAccessor
    {
        private readonly Dictionary<string, string> _settings = new() { ["GameTag"] = "PLAYERONE" };

        public Task<string?> GetSetting(string key, CancellationToken cancellationToken = default, Guid? userId = null)
        {
            if (key == DifficultyGlow.SettingKey) return Task.FromResult(http.HttpContext?.Request.Query.ContainsKey("unlit") == true ? "true" : null);
            return Task.FromResult(_settings.GetValueOrDefault(key));
        }

        public Task<MixEnum> GetSelectedMix(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(MixEnum.Phoenix2);
        }

        public Task SetSelectedMix(MixEnum mix, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task SetSetting(string key, string value, CancellationToken cancellationToken = default)
        {
            _settings[key] = value;
            return Task.CompletedTask;
        }

        public Task ClearSetting(string key, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class WhoeverIsAsked(IHttpContextAccessor http) : ICurrentUserAccessor
    {
        public static readonly User PlayerOne = Player("11111111-1111-1111-1111-111111111111", "PlayerOne");
        private static readonly User PlayerSix = Player("66666666-6666-6666-6666-666666666666", "PlayerSix");

        private string Asked => http.HttpContext is { Request: var request } ? $"{request.QueryString}{request.Headers.Referer}" : string.Empty;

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

    private sealed class MadeUpAnswers : MadeUpMediator
    {
        private static readonly string[] Everybodys =
        {
            "World", "Brazil", "Canada", "Chile", "France", "Germany", "Indonesia", "Korea", "New Zealand", "Spain", "United States of America"
        };

        protected override object AnswerTo(object request)
        {
            return request switch
            {
                GetChartsQuery { ChartIds: { } asked } week => SampleWeek.Keys.Select(key => key.Chart with { Mix = week.Mix }).Where(chart => asked.Contains(chart.Id)).DistinctBy(chart => chart.Id).ToArray(),
                GetChartsQuery charts => PhoenixTwoSongs.ChartsOn(charts.Mix),
                GetChartListQuery list => SampleChartLists.Answer(list),
                GetPlayersChartsQuery theirs => SampleChartLists.Answer(theirs),
                GetMixNumbersQuery numbers => FilteredSongs.Answer(numbers),
                GetSongsAtAddressQuery song => MadeUpSongPages.Answer(song),
                GetMixPageQuery mix => MadeUpMixPages.Answer(mix),
                GetSongArtistQuery artist => MadeUpSongPages.Answer(artist),
                GetStepArtistQuery artist => MadeUpSongPages.Answer(artist),
                GetPeopleListQuery people => MadeUpSongPages.Answer(people),
                GetWeeklyChartsQuery => SampleWeek.Keys.Where(key => !key.Daily).Select(key => new WeeklyTournamentChart(key.Chart.Id, DateTimeOffset.UtcNow.AddDays(1))).ToArray(),
                GetWeeklyChartEntriesQuery { ChartId: { } chart } => YoursOn(SampleWeek.Keys.First(key => key.Chart.Id == chart)).Select(yours => new WeeklyTournamentEntry(WhoeverIsAsked.PlayerOne.Id, chart, yours.Score, yours.Plate, false, null, 20)).ToArray(),
                GetDailyStepQuery => TodaysStep(),
                GetDailyStepEntriesQuery => YoursToday(),
                GetChartsNotYetFeaturedQuery hidden => PhoenixTwoSongs.ChartsOn(hidden.Mix).Where(chart => chart.Type == ChartType.CoOp || (int)chart.Level is >= 10 and < 29).OrderByDescending(chart => (int)chart.Level).ThenBy(chart => chart.Song.Name.ToString()).ToArray(),
                GetTranslatedSongNamesQuery => PhoenixTwoSongs.KoreanNames,
                GetElsewhereQuery elsewhere => OtherMixes.Beside(elsewhere.Mix),
                GetMixListQuery => OtherMixes.Mixes,
                GetFilterOptionsQuery options => FilteredSongs.Answer(options),
                GetPqlHelpQuery help => FilteredSongs.Answer(help),
                GetPublicCommunitiesQuery => Everybodys.Select((name, at) => Community(name, 1000 - at)).ToArray(),
                GetMyCommunitiesQuery => new[]
                {
                    Community("Example Crew", 12), Community("World", 9000), Community("Canada", 80), Community("Sample Club", 3),
                    Community("United States of America", 700)
                },
                GetPlayerStatsQuery stats => new PlayerStatsRecord(stats.UserId, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 22.2, 22.8),
                StartOfficialImportCommand { Source: StoredCredentialSource { Ciphertext: var end } } => EndingIn(end),
                StartOfficialImportCommand { Source: TypedCredentialSource typed } => EndingIn(typed.Username.Reveal(), typed.Password.Reveal()),
                StoreImportCredentialCommand => new StoredImportCredential(Guid.NewGuid(), nameof(ImportStartOutcome.CoolingDown)),
                _ => throw Nobody(request)
            };
        }

        protected override bool Hears(object command)
        {
            return command is ForgetAllImportCredentialsCommand or RegisterWeeklyChartScoreCommand or RecordDailyStepScoreCommand;
        }

        private static IEnumerable<SampleEntry> YoursOn(DeckKey key) => SampleWeek.BoardOf(key).Where(entry => entry.Mark == PlayerMark.You);

        private static DeckKey DailyStep => SampleWeek.Keys.Single(key => key.Daily);

        private static DailyStepBoard TodaysStep() => new(DailyStep.Chart.Id, DateTimeOffset.UtcNow, false, DateTimeOffset.UtcNow.AddHours(2));

        private static DailyStepEntry[] YoursToday() => YoursOn(DailyStep).Select(entry => new DailyStepEntry(WhoeverIsAsked.PlayerOne.Id, DailyStep.Chart.Id, entry.Score, entry.Plate, false, 20, ChallengeEntrySource.Official)).ToArray();

        private static ImportStartResult EndingIn(string outcome, string? password = null)
        {
            if (password != null) Logins.Enqueue($"{outcome} {password}");
            return new ImportStartResult(Enum.Parse<ImportStartOutcome>(outcome), TimeSpan.FromMinutes(4));
        }

        private static CommunityOverviewRecord Community(string name, int members)
        {
            return new CommunityOverviewRecord(name, CommunityPrivacyType.Public, members, false, Guid.NewGuid());
        }
    }
}
