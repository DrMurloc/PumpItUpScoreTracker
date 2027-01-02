using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.E2E.Storybook.Search;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Security;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using ScoreTracker.Web.Services.Search;
using Xunit;

namespace ScoreTracker.Tests.Components.Search;

public sealed class SearchEndpointsTests : IAsyncLifetime
{
    private const string Kept = "max-age=31536000, immutable";

    private static readonly User Owner = new(Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713"), "Owner", true,
        null, new Uri("https://piu.test/owner.png"), null);

    private static readonly User PlayerOne = new(Guid.NewGuid(), "PlayerOne", false, null,
        new Uri("https://piu.test/one.png"), null);

    private readonly WebApplication _app;
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly List<string> _logged = new();
    private readonly FakeFeatureToggles _toggles = new();
    private HttpClient _client = null!;
    private User? _viewer;

    public SearchEndpointsTests()
    {
        _currentUser.Setup(c => c.IsLoggedIn).Returns(() => _viewer != null);
        _currentUser.Setup(c => c.User).Returns(() => _viewer!);
        _mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.IncludeGhosts), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetChartsQuery q, CancellationToken _) =>
                new[] { ChartSlugsTests.BuildChart(song: "Gargoyle", mix: q.Mix) });
        _mediator.Setup(m => m.Send(It.Is<GetTranslatedSongNamesQuery>(q => q.CultureCode == "ko-KR"),
            It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Name, Name> { ["Gargoyle"] = "가고일" });
        GivenCommunities("World", "Brazil");
        _mediator.Setup(m => m.Send(It.IsAny<GetElsewhereQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Elsewhere([new SongToFind(ChartSlugsTests.BuildChart(song: "Adios").Song, MixEnum.XX, "Everglow", false)], [], []));
        _mediator.Setup(m => m.Send(It.IsAny<GetMixListQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([new MixInAList(MixEnum.XX, 2019, 1, 9, 1, [])]);
        _mediator.Setup(m => m.Send(It.IsAny<SearchPlayersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new PlayerSearchHit(Owner.Id, "Roxy", null, new Uri("https://piu.test/roxy.png"), null,
                    PlayerVisibility.PublicOnly)
            });
        _mediator.Setup(m => m.Send(It.IsAny<SearchOfficialBoardTagsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OfficialPlayerRecord>());

        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders().SetMinimumLevel(LogLevel.Debug).AddProvider(new Written(_logged));
        builder.Services.AddControllers().ConfigureApplicationPartManager(parts =>
        {
            parts.ApplicationParts.Clear();
            parts.ApplicationParts.Add(new AssemblyPart(typeof(SearchController).Assembly));
        });
        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton(_mediator.Object).AddSingleton(_currentUser.Object)
            .AddSingleton<IFeatureToggleReader>(_toggles).AddSingleton(SearchDestinationsBuilderTests.Texts)
            .AddSingleton(Mock.Of<IHardmodeChartReader>(charts => charts.GetQualifyingCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()) == Task.FromResult<IReadOnlyList<HardmodeChartEntry>>(Array.Empty<HardmodeChartEntry>()) &&
                                                                    charts.GetMostHeldCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()) == Task.FromResult<IReadOnlyList<HardmodeChartEntry>>(Array.Empty<HardmodeChartEntry>())))
            .AddSingleton(Mock.Of<IUiSettingsAccessor>()).AddScoped<DifficultyGlow>()
            .AddScoped<FeatureGate>().AddScoped<SearchFiles>().AddScoped<SearchPeople>();
        builder.Services.AddRateLimiter(o =>
        {
            o.AddPolicy<string, SearchLimit>(SearchLimit.PolicyName);
            o.OnRejected = (_, _) => throw new InvalidOperationException("The API's refusal ran.");
        });
        _app = builder.Build();
        _app.Use((context, next) =>
        {
            if (_viewer != null)
                context.User = new ClaimsPrincipal(new ClaimsIdentity(
                    new[] { new Claim(ClaimTypes.NameIdentifier, _viewer.Id.ToString()) }, "Test"));
            return next(context);
        });
        _app.UseRouting();
        _app.UseRateLimiter();
        _app.MapControllerRoute("search", "{controller}/{action}");
    }

    public async Task InitializeAsync()
    {
        await _app.StartAsync();
        _client = new HttpClient { BaseAddress = new Uri(_app.Urls.First()) };
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    private void GivenCommunities(params string[] names)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetPublicCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(names.Select(n =>
                new CommunityOverviewRecord(n, CommunityPrivacyType.Public, 2, false, Guid.NewGuid())));
    }

    private async Task<string> Address(Func<SearchFiles, Task<string>> of)
    {
        await using var scope = _app.Services.CreateAsyncScope();
        return await of(scope.ServiceProvider.GetRequiredService<SearchFiles>());
    }

    private async Task<string> SearchFileOfToday()
    {
        await using var scope = _app.Services.CreateAsyncScope();
        return Encoding.UTF8.GetString((await scope.ServiceProvider.GetRequiredService<SearchFiles>().Songs(MixEnum.Phoenix2)).Content);
    }

    private Task<string> SongsAddress(MixEnum mix = MixEnum.Phoenix2)
    {
        return Address(files => files.SongsAddress(mix));
    }

    private Task<string> DestinationsAddress(string language = "en-US", MixEnum mix = MixEnum.Phoenix2)
    {
        return Address(files => files.DestinationsAddress(mix, language));
    }

    private async Task<(string? Kept, string Body)> Get(string address)
    {
        var response = await _client.GetAsync(address);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType!.MediaType);
        return (response.Headers.NonValidated["Cache-Control"].ToString(), await response.Content.ReadAsStringAsync());
    }

    private Task<HttpResponseMessage> Ask(string name, string mix = "phoenix-2", string? origin = null)
    {
        return Post($"/Search/People/{mix}", new Dictionary<string, string> { ["name"] = name }, origin);
    }

    private Task<HttpResponseMessage> End(string how, string asked, string screen, string? origin = null)
    {
        return Post("/Search/Ended", new Dictionary<string, string>
        {
            ["how"] = how, ["asked"] = asked, ["screen"] = screen
        }, origin);
    }

    private CountSearchCommand[] Counted()
    {
        return _mediator.Invocations.SelectMany(i => i.Arguments).OfType<CountSearchCommand>().ToArray();
    }

    private Task<HttpResponseMessage> Post(string address, Dictionary<string, string> form, string? origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, address) { Content = new FormUrlEncodedContent(form) };
        request.Headers.Add("Origin", origin ?? _client.BaseAddress!.GetLeftPart(UriPartial.Authority));
        return _client.SendAsync(request);
    }

    [Fact]
    public async Task TheSongsOfAnyMixComeAsOneFileKeptUnderTheHashOfWhatIsInIt()
    {
        foreach (var mix in Enum.GetValues<MixEnum>())
        {
            var address = await SongsAddress(mix);
            var (kept, body) = await Get(address);

            Assert.Equal($"public, {Kept}", kept);
            Assert.StartsWith($"/Search/Songs/{ChartSlugs.MixSlug(mix)}/", address);
            var song = JsonDocument.Parse(body).RootElement[0];
            Assert.Equal(("Gargoyle", "가고일", $"/Charts/{ChartSlugs.MixSlug(mix)}/gargoyle"),
                (song.GetProperty("name").GetString(), song.GetProperty("korean").GetString(),
                    song.GetProperty("to").GetString()));
        }
    }

    [Fact]
    [Trait("Verifies", "GHOST-003")]
    public async Task ASongWhoseOnlyChartIsAGhostIsInTheFileToo()
    {
        _mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.IncludeGhosts), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                ChartSlugsTests.BuildChart(song: "Midnight Sonata", mix: MixEnum.Rise, level: 23, type: ChartType.Single) with { IsGhost = true }
            });

        var song = JsonDocument.Parse((await Get(await SongsAddress(MixEnum.Rise))).Body).RootElement[0];

        Assert.Equal(("Midnight Sonata", "~s23"), (song.GetProperty("name").GetString(), song.GetProperty("charts").GetString()));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task TheSongsAreReadOnceForTheirAddressAndEverybodyWhoAsksForTheFile()
    {
        var address = await SongsAddress();
        var file = await Get(address);
        _viewer = PlayerOne;

        Assert.Equal(($"public, {Kept}", file.Body), await Get(address));
        Assert.Equal(("no-store", file.Body), await Get("/Search/Songs/phoenix-2/old"));
        _mediator.Verify(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("gzip", true)]
    [InlineData("br, GZIP;q=0.5", true)]
    [InlineData("br", false)]
    [InlineData("gzip;q=0", false)]
    [InlineData(null, false)]
    [Trait("Verifies", "SEARCH-012")]
    public async Task ABrowserThatTakesGzipGetsTheSongsPackedInUnder35Kilobytes(string? takes, bool isPacked)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PhoenixTwoSongs.ChartsOn(MixEnum.Phoenix2));
        _mediator.Setup(m => m.Send(It.IsAny<GetTranslatedSongNamesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Name, Name>(PhoenixTwoSongs.KoreanNames));
        var address = await SongsAddress();
        var asked = new HttpRequestMessage(HttpMethod.Get, address);
        asked.Headers.TryAddWithoutValidation("Accept-Encoding", takes);

        var response = await _client.SendAsync(asked);

        var sent = await response.Content.ReadAsByteArrayAsync();
        await using var unpacked = new GZipStream(new MemoryStream(sent), CompressionMode.Decompress);
        var plain = await SearchFileOfToday();
        Assert.Equal(isPacked ? ["gzip"] : [], response.Content.Headers.ContentEncoding);
        Assert.Equal(["Accept-Encoding"], response.Headers.Vary);
        Assert.Equal($"public, {Kept}", response.Headers.NonValidated["Cache-Control"].ToString());
        Assert.Equal(plain, isPacked ? await new StreamReader(unpacked).ReadToEndAsync() : Encoding.UTF8.GetString(sent));
        Assert.InRange(sent.Length, 1, isPacked ? 35 * 1024 : int.MaxValue);
    }

    [Fact]
    public async Task AChangedListGetsANewAddressAndTheOldOneAnswersWithTodaysAndIsNotKept()
    {
        var old = await DestinationsAddress();
        Assert.Equal($"private, {Kept}", (await Get(old)).Kept);

        GivenCommunities("World", "Brazil", "Sample Club");
        var (kept, body) = await Get(old);

        Assert.Equal("no-store", kept);
        Assert.Contains("Sample Club", body);
        ((MemoryCache)_app.Services.GetRequiredService<IMemoryCache>()).Clear();
        var today = await DestinationsAddress();
        Assert.NotEqual(old, today);
        Assert.Equal(($"private, {Kept}", body), await Get(today));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task WhatAToggleHidesReachesOnlyWhoSeesItEvenWithTheAddressOfSomebodyWhoDoes()
    {
        _toggles.Set(FeatureToggle.Leaderboards, FeatureState.SemiDark);
        _viewer = Owner;
        var owners = await DestinationsAddress();
        Assert.Contains("/Leaderboards/Rankings", (await Get(owners)).Body);

        foreach (var outsider in new[] { PlayerOne, null })
        {
            _viewer = outsider;
            var (kept, body) = await Get(owners);

            Assert.Equal("no-store", kept);
            Assert.DoesNotContain("\"/Leaderboards/", body);
            Assert.DoesNotContain("By the Numbers", body);
            Assert.NotEqual(owners, await DestinationsAddress());
            Assert.Equal($"private, {Kept}", (await Get(await DestinationsAddress())).Kept);
        }
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task TheRestIsOneFileForEverybodyKeptForADayAndReadOnce()
    {
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        var visitors = await Get("/Search/Elsewhere/phoenix-2");
        _viewer = PlayerOne;

        Assert.Equal(visitors, await Get("/Search/Elsewhere/phoenix-2"));
        Assert.Equal("public, max-age=86400", visitors.Kept);
        Assert.Equal("Adios", JsonDocument.Parse(visitors.Body).RootElement.GetProperty("songs")[0].GetProperty("name").GetString());
        _mediator.Verify(m => m.Send(It.IsAny<GetElsewhereQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/Search/Elsewhere/phoenix2")).StatusCode);
    }

    [Theory]
    [InlineData(FeatureState.Dark, false)]
    [InlineData(FeatureState.SemiDark, true)]
    [Trait("Verifies", "SEARCH-012")]
    [Trait("Verifies", "TOGGLE-003")]
    public async Task WhileTheRestIsHiddenItReachesOnlyTheOwnerAndNobodyKeepsIt(FeatureState state, bool isForTheOwner)
    {
        _toggles.Set(FeatureToggle.EveryMix, state);
        _viewer = Owner;
        var owners = await _client.GetAsync("/Search/Elsewhere/phoenix-2");
        Assert.Equal((isForTheOwner ? HttpStatusCode.OK : HttpStatusCode.NotFound, "no-store"), (owners.StatusCode, owners.Headers.CacheControl!.ToString()));

        foreach (var outsider in new[] { PlayerOne, null })
        {
            _viewer = outsider;
            var response = await _client.GetAsync("/Search/Elsewhere/phoenix-2");

            Assert.Equal((HttpStatusCode.NotFound, "no-store"), (response.StatusCode, response.Headers.CacheControl!.ToString()));
            Assert.DoesNotContain("Adios", await response.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task NoFileSaysAnythingAboutWhoIsLooking()
    {
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        _viewer = PlayerOne;
        var (songs, destinations, elsewhere) = (await Get(await SongsAddress()), await Get(await DestinationsAddress()), await Get("/Search/Elsewhere/phoenix-2"));

        foreach (var body in new[] { songs.Body, destinations.Body, elsewhere.Body })
        {
            Assert.DoesNotContain("PlayerOne", body);
            Assert.DoesNotContain(PlayerOne.Id.ToString(), body);
        }

        Assert.Contains("/Player/{me}/Sessions", destinations.Body);
        _viewer = Owner;
        Assert.Equal(destinations.Body, (await Get(await DestinationsAddress())).Body);
    }

    [Theory]
    [InlineData("/Search/Songs/phoenix2/x")]
    [InlineData("/Search/Songs/2/x")]
    [InlineData("/Search/Destinations/Phoenix%202/en-US/x")]
    [InlineData("/Search/Destinations/phoenix-2/en/x")]
    [InlineData("/Search/Destinations/phoenix-2/EN-us/x")]
    [InlineData("/Search/Destinations/phoenix-2/de-DE/x")]
    public async Task AMixOrALanguageTheSiteDoesNotHaveIsAnsweredWithoutReadingAnything(string address)
    {
        var response = await _client.GetAsync(address);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        _mediator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PeopleAreAnsweredToThisSiteAloneAndNeverKept()
    {
        var response = await Ask(" roxy ");

        Assert.Equal("no-store", response.Headers.CacheControl!.ToString().Split(',')[0]);
        var person = Assert.Single((await response.Content.ReadFromJsonAsync<SearchPerson[]>())!);
        Assert.Equal(("Roxy", $"/Player/{Owner.Id}"), (person.Name, person.To));
        _mediator.Verify(m => m.Send(It.Is<SearchPlayersQuery>(q => q.Term == "roxy"), It.IsAny<CancellationToken>()));
        _mediator.Invocations.Clear();

        Assert.Equal(HttpStatusCode.BadRequest, (await Ask("roxy", origin: "https://elsewhere.example")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Ask("roxy", "phoenix2")).StatusCode);
        Assert.Equal("[]", await (await Ask("  ")).Content.ReadAsStringAsync());
        Assert.False((await Ask(new string('x', 5000))).IsSuccessStatusCode);
        Assert.Empty(_mediator.Invocations);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task WhatWasTypedIsInNoLog()
    {
        await Ask("SecretName");
        _mediator.Setup(m => m.Send(It.IsAny<SearchPlayersQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("The database is away."));
        Assert.Equal(HttpStatusCode.InternalServerError, (await Ask("SecretName")).StatusCode);

        Assert.NotEmpty(_logged);
        Assert.DoesNotContain(_logged, line => line.Contains("SecretName", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task MoreThanAPersonCanTypeIsRefusedForThatOneAlone()
    {
        for (var ask = 0; ask < SearchLimit.AsksPerMinute; ask++)
            Assert.Equal(HttpStatusCode.OK, (await Ask("roxy")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Ask("roxy")).StatusCode);

        _viewer = PlayerOne;
        Assert.Equal(HttpStatusCode.OK, (await Ask("roxy")).StatusCode);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ASearchEndsInOneOfTwelveWaysAndNothingElseIsTaken()
    {
        var ends = new Dictionary<string, SearchEnd>
        {
            ["taken"] = SearchEnd.Taken, ["answers"] = SearchEnd.LeftWithAnswers, ["nothing"] = SearchEnd.LeftWithNothing
        };
        var expected = new List<CountSearchCommand>();
        foreach (var (how, ended) in ends)
        foreach (var asked in new[] { "question", "short" })
        foreach (var screen in new[] { "phone", "desktop" })
        {
            expected.Add(new CountSearchCommand(ended, asked == "question", screen == "phone"));
            Assert.Equal(HttpStatusCode.NoContent, (await End(how, asked, screen)).StatusCode);
        }

        Assert.Equal(12, expected.Distinct().Count());
        Assert.Equal(expected, Counted());
        _mediator.Invocations.Clear();

        foreach (var (how, asked, screen) in new[]
                 {
                     ("", "short", "phone"), ("0", "short", "phone"), ("Taken", "short", "phone"),
                     ("taken,nothing", "short", "phone"), ("how do i pass d22?", "short", "phone"),
                     ("taken", "", "phone"), ("taken", "true", "phone"), ("taken", "short", ""),
                     ("taken", "short", "tablet")
                 })
            Assert.Equal(HttpStatusCode.BadRequest, (await End(how, asked, screen)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await End("taken", "short", "phone", "https://elsewhere.example")).StatusCode);
        Assert.False((await _client.GetAsync("/Search/Ended?how=taken&asked=short&screen=phone")).IsSuccessStatusCode);
        Assert.Empty(_mediator.Invocations);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ACountThatCannotBeSavedIsLostWithoutAWordAndNoLogSaysHowASearchEnded()
    {
        _viewer = PlayerOne;
        await End("nothing", "question", "phone");
        _mediator.Setup(m => m.Send(It.IsAny<CountSearchCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("The database is away."));

        Assert.True((await End("nothing", "question", "phone")).IsSuccessStatusCode);

        Assert.NotEmpty(_logged);
        Assert.All(new[] { "nothing", "question", "phone", "The database is away.", PlayerOne.Id.ToString(), "PlayerOne" },
            kept => Assert.DoesNotContain(_logged, line => line.Contains(kept, StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task MoreCountsThanAPersonCanSendAreRefused()
    {
        for (var count = 0; count < SearchLimit.AsksPerMinute; count++)
            Assert.Equal(HttpStatusCode.NoContent, (await End("taken", "short", "desktop")).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await End("taken", "short", "desktop")).StatusCode);
        Assert.Equal(SearchLimit.AsksPerMinute, Counted().Length);
    }

    private sealed class Written(List<string> lines) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            lock (lines) lines.Add($"{formatter(state, exception)} {exception}");
        }

        public void Dispose()
        {
        }
    }
}
