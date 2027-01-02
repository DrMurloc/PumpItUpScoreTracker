using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Localization;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web;
using ScoreTracker.Web.Services;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class StaticHeadResolverTests
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly FakeFeatureToggles _toggles = new();
    private readonly Guid _chartId = Guid.NewGuid();

    private StaticHeadResolver Build()
    {
        var urls = new ChartUrlResolver(_mediator.Object);
        return new StaticHeadResolver(urls, _mediator.Object, PassThroughLocalizer(),
            new PlainTierLists(_mediator.Object, new MemoryCache(new MemoryCacheOptions())),
            new FeatureGate(_toggles, Mock.Of<ICurrentUserAccessor>()));
    }

    private static IStringLocalizer<App> PassThroughLocalizer()
    {
        var localizer = new Mock<IStringLocalizer<App>>();
        localizer.Setup(l => l[It.IsAny<string>()])
            .Returns((string key) => new LocalizedString(key, key));
        localizer.Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string key, object[] args) => new LocalizedString(key, string.Format(key, args)));
        return localizer.Object;
    }

    [Theory]
    [Trait("Verifies", "SEO-003")]
    [Trait("Verifies", "SEO-004")]
    [Trait("Verifies", "SEO-020")]
    [InlineData(MixEnum.Phoenix2, "Good Night by Dreamcatcher: 3 charts, 135 BPM", "135 BPM, 1:58, 3 charts, S20, D8, 4 mixes since 2016. Only 2 songs have more charts. Phoenix 2 has 2 of its 3 charts.")]
    [InlineData(MixEnum.Fiesta2, "Good Night by Dreamcatcher: 3 charts, 135 BPM", "135 BPM, 1:58, 3 charts, S20, D8, 4 mixes since 2016. Only 2 songs have more charts. Last on Phoenix 2, in 2026.")]
    public async Task ASongsHeadSaysWhatItIsWhatIsRareAboutItAndWhereItStands(MixEnum inView, string title, string description)
    {
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        _mediator.Setup(m => m.Send(new GetSongsAtAddressQuery("good-night", inView, null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SongsAtAnAddress(SongPages.Known, SongPages.OfGoodNight(), []));

        var head = await Build().Resolve("/Songs/good-night", inView, CancellationToken.None);

        Assert.Equal((title, description), (head!.Title, head.Description));
        Assert.Equal(("https://piuscores.arroweclip.se/Songs/good-night", "https://piuimages.test/good-night.png", "Good Night"), (head.Canonical, head.OgImage, head.SongName));
        Assert.Equal(["Dreamcatcher"], head.ArtistsOfASongsPage);
    }

    [Theory]
    [Trait("Verifies", "SEO-020")]
    [InlineData("Aleph-0", "LeaF", "Aleph-0 by LeaF: 1 chart", "1 chart, S20 to S24, 2 mixes since 2025. It’s on Phoenix 2.")]
    [InlineData("Bust Back", "Unknown", "Bust Back: 1 chart", "1 chart, S20 to S24, 2 mixes since 2025. It’s on Phoenix 2.")]
    public async Task WhatNobodyKnowsIsLeftOutOfASongsHead(string name, string credit, string title, string description)
    {
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        var song = SongPages.ASong(name, credit);
        var chart = SongPages.AChart(song, ChartType.Single, MixEnum.Phoenix2, null, SongPages.On(MixEnum.Rise, 20), SongPages.On(MixEnum.Phoenix2, 20), SongPages.On(MixEnum.Phoenix2, 24));
        _mediator.Setup(m => m.Send(It.IsAny<GetSongsAtAddressQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SongsAtAnAddress(SongPages.Known, new SongPage(song, [MixEnum.Rise, MixEnum.Phoenix2], [chart]), []));

        var head = await Build().Resolve("/Songs/whatever", MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal((title, description), (head!.Title, head.Description));
        Assert.Empty(head.ArtistsOfASongsPage!);
    }

    [Fact]
    [Trait("Verifies", "SEO-004")]
    [Trait("Verifies", "SEO-010")]
    [Trait("Verifies", "SEO-020")]
    public async Task WhereTwoSongsShareTheAddressTheHeadNamesBothAndHasNoPictureAndNoRecording()
    {
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        _mediator.Setup(m => m.Send(new GetSongsAtAddressQuery("step", MixEnum.Phoenix2, null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SongsAtAnAddress(SongPages.Known, null, [SongPages.InShort("STEP", "SID-Sound", MixEnum.Prime2, MixEnum.Phoenix2), SongPages.InShort("Step", "KARA", MixEnum.Prime)]));

        var head = await Build().Resolve("/Songs/step", MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(("STEP, two songs", "2 songs are called STEP: one by SID-Sound, on Prime 2 to Phoenix 2; one by KARA, on Prime."), (head!.Title, head.Description));
        Assert.Equal(("https://piuscores.arroweclip.se/Songs/step", null, null), (head.Canonical, head.OgImage, head.SongName));
    }

    [Fact]
    [Trait("Verifies", "SEO-003")]
    [Trait("Verifies", "SEO-018")]
    public async Task TheSongListsHeadCountsTheSongsOfTheMixInView()
    {
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        _mediator.Setup(m => m.Send(new GetChartsQuery(MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "Slam", "Slam", "Bee" }.Select((song, level) => ChartSlugsTests.BuildChart(Guid.NewGuid(), song, MixEnum.Phoenix2, level + 5, ChartType.Single)).ToArray());

        var head = await Build().Resolve("/Songs", MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(("Phoenix 2 song list", "2 songs on Phoenix 2, with levels, step artists, BPM and each mix they were on.", "https://piuscores.arroweclip.se/Songs", null), (head!.Title, head.Description, head.Canonical, head.OgImage));
    }

    [Theory]
    [Trait("Verifies", "SEO-003")]
    [Trait("Verifies", "SEO-018")]
    [InlineData("/Artists", Listed.SongArtists, "Song Artists on Phoenix 2", "1,227 song artists on Phoenix 2, with their songs and every mix they were on.")]
    [InlineData("/stepartists/", Listed.StepArtists, "Step Artists on Phoenix 2", "1,227 step artists on Phoenix 2, with the charts they made and their levels.")]
    public async Task TheHeadsOfTheListsOfPeopleCountThoseOfTheMixInView(string path, Listed of, string title, string description)
    {
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        _mediator.Setup(m => m.Send(It.Is<GetPeopleListQuery>(asked => asked.Of == of && asked.Mixes.Single() == MixEnum.Phoenix2 && asked.Filter == null && asked.UserId == null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PeopleListPage([], 1_227, 1, 0));

        var head = await Build().Resolve(path, MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal((title, description, $"https://piuscores.arroweclip.se/{of}".Replace("/SongArtists", "/Artists"), null), (head!.Title, head.Description, head.Canonical, head.OgImage));
    }

    [Fact]
    [Trait("Verifies", "SEO-003")]
    [Trait("Verifies", "SEO-004")]
    [Trait("Verifies", "SEO-021")]
    public async Task ASongArtistsHeadSaysHowMuchTheyMadeAndFromWhichSongToWhich()
    {
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        var page = new SongArtistPage("BanYa", "/Artists/banya", SongPages.Known)
        {
            AlsoAs = ["BanYa Production"], Songs = 101, Charts = 1_011, SongsOnTheMix = 92, LastOn = MixEnum.Phoenix2, HaveMadeMore = 3,
            Came = [new SongsOfAMix(MixEnum.Exceed, [new SongOfAnArtist(SongPages.ASong("Bee", "BanYa"), true)]), new SongsOfAMix(MixEnum.Prime, [new SongOfAnArtist(SongPages.ASong("Newest", "BanYa"), true)])]
        };
        _mediator.Setup(m => m.Send(new GetSongArtistQuery("banya", MixEnum.Phoenix2, null), It.IsAny<CancellationToken>())).ReturnsAsync(new ArtistAtAnAddress<SongArtistPage>(page, null));

        var head = await Build().Resolve("/Artists/banya", MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(("BanYa: 101 songs and every chart", "Only 3 names have more songs in the catalog. 92 of 101 are on Phoenix 2. From Bee on Exceed (2004) to Newest on Prime (2014)."), (head!.Title, head.Description));
        Assert.Equal(("https://piuscores.arroweclip.se/Artists/banya", null, "BanYa", true), (head.Canonical, head.OgImage, head.OfAnArtist!.Name, head.OfAnArtist.MakesSongs));
        Assert.Equal(["BanYa Production"], head.OfAnArtist.AlsoAs);
    }

    [Theory]
    [Trait("Verifies", "SEO-021")]
    [InlineData(ChartType.Double, 26, "Nobody has more charts. The hardest is Paradoxx D26.")]
    [InlineData(ChartType.CoOp, 2, "Nobody has more charts.")]
    public async Task AStepArtistsHeadSaysHowManyChartsAndWhichIsTheHardest(ChartType type, int level, string description)
    {
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        var page = new StepArtistPage("NIMGO", "/StepArtists/nimgo", SongPages.Known, SongPages.AChart(SongPages.ASong("Paradoxx", "SLAM"), type, MixEnum.Phoenix2, null, SongPages.On(MixEnum.Phoenix2, level)).Chart) { Songs = 153, Charts = 745 };
        _mediator.Setup(m => m.Send(new GetStepArtistQuery("nimgo", MixEnum.Phoenix2, null), It.IsAny<CancellationToken>())).ReturnsAsync(new ArtistAtAnAddress<StepArtistPage>(page, null));

        var head = await Build().Resolve("/StepArtists/nimgo", MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(("NIMGO, step artist: 745 charts", description, "https://piuscores.arroweclip.se/StepArtists/nimgo", false), (head!.Title, head.Description, head.Canonical, head.OfAnArtist!.MakesSongs));
    }

    [Fact]
    [Trait("Verifies", "SEO-003")]
    [Trait("Verifies", "SEO-018")]
    public async Task TheListOfMixesSaysHowManyThereAreAndAsksForNothing()
    {
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);

        var head = await Build().Resolve("/mixes/", MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(("Mixes since 1999", "33 mixes in order, with the songs each one brought, kept and dropped.", "https://piuscores.arroweclip.se/Mixes", null), (head!.Title, head.Description, head.Canonical, head.OgImage));
        Assert.Empty(_mediator.Invocations);
    }

    [Theory]
    [Trait("Verifies", "SEO-004")]
    [Trait("Verifies", "SEO-022")]
    [InlineData(MixEnum.Phoenix2, 29, "686 songs and 4,940 charts, since Jul 9, 2026. 29 songs were new, and what was uprated, downrated, added and taken out since Phoenix.")]
    [InlineData(MixEnum.Prex2, 0, "686 songs and 4,940 charts, since Jul 9, 2026. It brought no new song, and what was uprated, downrated, added and taken out since The Premiere 2.")]
    [InlineData(MixEnum.Rise, 84, "686 songs and 4,940 charts, since Jul 9, 2026. 84 songs were new.")]
    [InlineData(MixEnum.RiseArcade, 0, "686 songs and 4,940 charts, since Jul 9, 2026. It brought no new song.")]
    [InlineData(MixEnum.FirstDanceFloor, 1, "686 songs and 4,940 charts, since Jul 9, 2026. 1 song was new.")]
    public async Task AMixsHeadHasItsNumbersAndWhatItsComparedWithWhateverIsInView(MixEnum mix, int fresh, string description)
    {
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        var changed = new WhatChanged(mix.GetMixToCompareWith(), mix, new Dictionary<MixChange, int> { [MixChange.Uprated] = 302 });
        _mediator.Setup(m => m.Send(new GetMixPageQuery(mix, null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MixPage(mix, new DateOnly(2026, 7, 9)) { Songs = 686, Charts = 4_940, NewSongs = fresh, Changed = changed });

        var head = await Build().Resolve($"/Mixes/{ChartSlugs.MixSlug(mix).ToUpperInvariant()}", MixEnum.XX, CancellationToken.None);

        Assert.Equal(($"{mix.GetName()} song list, and what changed", description), (head!.Title, head.Description));
        Assert.Equal(($"https://piuscores.arroweclip.se{mix.PagePath()}", null, changed), (head.Canonical, head.OgImage, head.OfAMix!.Changed));
    }

    [Fact]
    [Trait("Verifies", "SEO-022")]
    public async Task AMixNobodyHasTheSongsOfIsNamedAndSaysSo()
    {
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        _mediator.Setup(m => m.Send(new GetMixPageQuery(MixEnum.Pro, null), It.IsAny<CancellationToken>())).ReturnsAsync(new MixPage(MixEnum.Pro, null));

        var head = await Build().Resolve("/Mixes/pro", MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(("Pro", "Its songs aren’t known yet.", null), (head!.Title, head.Description, head.OfAMix!.Changed));
    }

    [Theory]
    [Trait("Verifies", "SEO-004")]
    [Trait("Verifies", "SEO-022")]
    [InlineData(7, 3, true, "Phoenix 2 v1.02.0: 10 songs, 10 charts", "Oct 15, 2026. New songs: New 1, New 2, New 3, New 4, New 5. The hardest is DROP FRONT!ER D27.")]
    [InlineData(0, 1, false, "Phoenix 2 v1.02.0: 1 song, 1 chart", "The hardest is DROP FRONT!ER D27.")]
    public async Task AnUpdatesHeadSaysWhatItBrought(int newSongs, int olderSongs, bool isDayKnown, string title, string description)
    {
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        var page = new UpdatePage(new VersionStamp(MixEnum.Phoenix2, "1.02.0", isDayKnown ? new DateOnly(2026, 10, 15) : null, 30), Songs("New", newSongs), Songs("Older", olderSongs)) { Hardest = Songs("DROP FRONT!ER", 1)[0].Charts[0] with { Song = SongPages.ASong("DROP FRONT!ER", "xi") } };
        _mediator.Setup(m => m.Send(new GetUpdatePageQuery(MixEnum.Phoenix2, "1.02.0"), It.IsAny<CancellationToken>())).ReturnsAsync(new UpdateAtAnAddress(page));

        var head = await Build().Resolve("/Mixes/phoenix-2/1.02.0", MixEnum.Phoenix, CancellationToken.None);

        Assert.Equal((title, description, "https://piuscores.arroweclip.se/Mixes/phoenix-2/1.02.0", page.Name), (head!.Title, head.Description, head.Canonical, head.OfAnUpdate!.Update));

        static SongWithCharts[] Songs(string name, int many)
        {
            return Enumerable.Range(1, many).Select(at => SongPages.ASong($"{name} {at}", "Somebody"))
                .Select(song => new SongWithCharts(song, [SongPages.AChart(song, ChartType.Double, MixEnum.Phoenix2, null, SongPages.On(MixEnum.Phoenix2, 27)).Chart])).ToArray();
        }
    }

    [Theory]
    [Trait("Verifies", "SEO-004")]
    [Trait("Verifies", "TOGGLE-002")]
    [InlineData("/Mixes", FeatureState.SemiDark, 0)]
    [InlineData("/Mixes/phoenix-2", FeatureState.SemiDark, 0)]
    [InlineData("/Mixes/phoenix-2/1.02.0", FeatureState.Dark, 0)]
    [InlineData("/Mixes/no-such-mix", FeatureState.Live, 0)]
    [InlineData("/Mixes/phoenix-2/1.02.0/songs", FeatureState.Live, 0)]
    [InlineData("/Mixes/phoenix-2/1.00.0", FeatureState.Live, 1)]
    public async Task AnAddressWithoutAMixsPageHasTheBareHead(string path, FeatureState state, int timesAsked)
    {
        _toggles.Set(FeatureToggle.EveryMix, state);
        _mediator.Setup(m => m.Send(It.IsAny<GetUpdatePageQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new UpdateAtAnAddress(null, IsTheRelease: true));

        Assert.Null(await Build().Resolve(path, MixEnum.Phoenix2, CancellationToken.None));
        Assert.Equal(timesAsked, _mediator.Invocations.Count);
    }

    [Theory]
    [Trait("Verifies", "SEO-004")]
    [Trait("Verifies", "TOGGLE-002")]
    [InlineData("/Artists", FeatureState.SemiDark, 0)]
    [InlineData("/Artists/banya", FeatureState.SemiDark, 0)]
    [InlineData("/StepArtists/nimgo", FeatureState.Dark, 0)]
    [InlineData("/Artists/banya/s20", FeatureState.Live, 0)]
    [InlineData("/Artists/nobody", FeatureState.Live, 1)]
    [InlineData("/StepArtists/somebody-with-one", FeatureState.Live, 1)]
    public async Task AnAddressWithoutAnArtistsPageHasTheBareHead(string path, FeatureState state, int timesAsked)
    {
        _toggles.Set(FeatureToggle.EveryMix, state);
        _mediator.Setup(m => m.Send(It.IsAny<GetSongArtistQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ArtistAtAnAddress<SongArtistPage>(null, null));
        _mediator.Setup(m => m.Send(It.IsAny<GetStepArtistQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ArtistAtAnAddress<StepArtistPage>(null, "/Songs/4nt"));

        Assert.Null(await Build().Resolve(path, MixEnum.Phoenix2, CancellationToken.None));
        Assert.Equal(timesAsked, _mediator.Invocations.Count);
    }

    [Theory]
    [Trait("Verifies", "SEO-004")]
    [Trait("Verifies", "TOGGLE-002")]
    [InlineData("/Songs", FeatureState.SemiDark, false)]
    [InlineData("/Songs/good-night", FeatureState.SemiDark, false)]
    [InlineData("/Songs/good-night/s20", FeatureState.Live, false)]
    [InlineData("/Songs/no-such-song", FeatureState.Live, true)]
    public async Task AnAddressWithoutASongAndAHiddenPageHaveTheBareHead(string path, FeatureState state, bool isAskedFor)
    {
        _toggles.Set(FeatureToggle.EveryMix, state);
        _mediator.Setup(m => m.Send(It.IsAny<GetSongsAtAddressQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new SongsAtAnAddress(SongPages.Known, null, []));

        Assert.Null(await Build().Resolve(path, MixEnum.Phoenix2, CancellationToken.None));
        _mediator.Verify(m => m.Send(It.IsAny<GetSongsAtAddressQuery>(), It.IsAny<CancellationToken>()), isAskedFor ? Times.Once : Times.Never);
    }

    private static readonly Guid Winter = Guid.Parse("0d6c1f0a-2b57-4e0e-8a6b-5f1d3c9e7a42");

    [Theory]
    [InlineData("/MarchOfMurlocs", MixEnum.Phoenix, MixEnum.Phoenix, true, "/MarchOfMurlocs")]
    [InlineData("/MarchOfMurlocs", MixEnum.Phoenix2, MixEnum.Phoenix2, true, "/MarchOfMurlocs")]
    [InlineData("/MarchOfMurlocs", MixEnum.XX, MixEnum.Phoenix, true, "/MarchOfMurlocs")]
    [InlineData("/MarchOfMurlocs/0d6c1f0a-2b57-4e0e-8a6b-5f1d3c9e7a42", MixEnum.Phoenix2, MixEnum.Phoenix2, false, "/MarchOfMurlocs/0d6c1f0a-2b57-4e0e-8a6b-5f1d3c9e7a42")]
    [Trait("Verifies", "SEO-009")]
    public async Task AMarchOfMurlocsSeasonsHeadNamesItAndCountsTheSessionsOfTheBoardsItsPageShows(string path, MixEnum viewerMix, MixEnum asked, bool isLive, string canonical)
    {
        var season = new MoMSeasonSummary(Winter, "Winter 2026", DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddDays(80), isLive);
        MoMBoardView Board(ChartType type, int sessions) => new(Guid.NewGuid(), type, MixEnum.Phoenix, TimeSpan.FromMinutes(105),
            Enumerable.Range(1, sessions).Select(place => new MoMBoardRow(place, Guid.NewGuid(), Guid.NewGuid(), null, 1, 48_123, 30, 21.4, TimeSpan.Zero, DateTimeOffset.UnixEpoch, null)).ToArray(), null);
        _mediator.Setup(m => m.Send(new GetMoMSeasonPageQuery(asked, path == "/MarchOfMurlocs" ? null : Winter), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MoMSeasonPage(season, [Board(ChartType.Double, 2), Board(ChartType.Single, 1)], null, null));

        var head = await Build().Resolve(path, viewerMix, CancellationToken.None);

        Assert.Equal(("March of Murlocs · Winter 2026", $"https://piuscores.arroweclip.se{canonical}"), (head!.Title, head.Canonical));
        Assert.EndsWith("3 sessions on the Winter 2026 boards.", head.Description);
    }

    [Fact]
    [Trait("Verifies", "SEO-009")]
    public async Task TheRulesOfMarchOfMurlocsHaveAHeadOfTheirOwn()
    {
        var head = await Build().Resolve("/MarchOfMurlocs/Rules", MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(("March of Murlocs · How March of Murlocs works", "https://piuscores.arroweclip.se/MarchOfMurlocs/Rules"), (head!.Title, head.Canonical));
        Assert.StartsWith("One session of 1 hour 45 minutes.", head.Description);
    }

    [Theory]
    [InlineData("/PumbilityCalculator/phoenix-2", MixEnum.Phoenix, "Phoenix 2", "phoenix-2")]
    [InlineData("/PumbilityCalculator/phoenix", MixEnum.Phoenix2, "Phoenix", "phoenix")]
    [InlineData("/PumbilityCalculator", MixEnum.Phoenix2, "Phoenix 2", "phoenix-2")]
    [InlineData("/PumbilityCalculator", MixEnum.Phoenix, "Phoenix", "phoenix")]
    [InlineData("/PumbilityCalculator", MixEnum.XX, "Phoenix 2", "phoenix-2")]
    [Trait("Verifies", "SEO-003")]
    [Trait("Verifies", "SEO-008")]
    public async Task ThePumbilityCalculatorHeadIsOnePerMixAndSelfCanonical(string path, MixEnum viewerMix,
        string mixName, string canonicalSlug)
    {
        var head = await Build().Resolve(path, viewerMix, CancellationToken.None);

        Assert.NotNull(head);
        Assert.Equal($"PUMBILITY Calculator — {mixName}", head!.Title);
        Assert.Equal($"https://piuscores.arroweclip.se/PumbilityCalculator/{canonicalSlug}", head.Canonical);
        Assert.Contains("PUMBILITY formula", head.Description);
        Assert.Contains(mixName == "Phoenix 2" ? "Base(level) × (grade + plate)" : "Base(level) × grade", head.Description);
        Assert.NotNull(head.Calculator);
        Assert.Equal(mixName, head.Calculator!.MixName);
        Assert.Null(head.OgImage);
        Assert.Null(head.SongName);
        Assert.Null(head.MixDiff);
    }

    [Theory]
    [InlineData("/PhoenixCalculator/phoenix-2", MixEnum.Phoenix, "Phoenix 2", "phoenix-2")]
    [InlineData("/PhoenixCalculator/phoenix", MixEnum.Phoenix2, "Phoenix", "phoenix")]
    [InlineData("/PhoenixCalculator", MixEnum.Phoenix2, "Phoenix 2", "phoenix-2")]
    [InlineData("/PhoenixCalculator", MixEnum.Phoenix, "Phoenix", "phoenix")]
    [InlineData("/PhoenixCalculator", MixEnum.XX, "Phoenix 2", "phoenix-2")]
    [Trait("Verifies", "SEO-008")]
    [Trait("Verifies", "PSCALC-006")]
    public async Task ThePhoenixCalculatorHeadIsOnePerMixAndSelfCanonical(string path, MixEnum viewerMix,
        string mixName, string canonicalSlug)
    {
        var head = await Build().Resolve(path, viewerMix, CancellationToken.None);

        Assert.NotNull(head);
        Assert.Equal($"Phoenix Score Calculator — {mixName}", head!.Title);
        Assert.Equal($"https://piuscores.arroweclip.se/PhoenixCalculator/{canonicalSlug}", head.Canonical);
        Assert.Contains("score formula", head.Description);
        Assert.Contains(mixName == "Phoenix 2" ? "AA 920k" : "AA 900k", head.Description);
        Assert.NotNull(head.ScoreCalculator);
        Assert.Equal(mixName, head.ScoreCalculator!.MixName);
        Assert.Null(head.Calculator);
    }

    [Theory]
    [InlineData("/PhoenixCalculator/xx")]
    [InlineData("/PhoenixCalculator/nonsense")]
    [InlineData("/PhoenixCalculator/phoenix-2/extra")]
    [Trait("Verifies", "SEO-004")]
    public async Task AMixWithoutPhoenixScoringOrAnUnknownSlugHasNoScoreCalculatorHead(string path)
    {
        Assert.Null(await Build().Resolve(path, MixEnum.Phoenix2, CancellationToken.None));
    }

    [Theory]
    [InlineData("/PumbilityCalculator/xx")]
    [InlineData("/PumbilityCalculator/nonsense")]
    [InlineData("/PumbilityCalculator/phoenix-2/doubles")]
    [Trait("Verifies", "SEO-004")]
    public async Task AMixWithoutAFormulaOrAnUnknownSlugHasNoCalculatorHead(string path)
    {
        Assert.Null(await Build().Resolve(path, MixEnum.Phoenix2, CancellationToken.None));
    }

    private const string LifeCalculator =
        "What a miss actually costs you, and how much clean combo it takes to earn it back.";

    private const string ChartRandomizer =
        "Draw random charts by type and level, then protect or veto what comes up.";

    private const string Leaderboards = "Where everyone who records their scores here stands, on every board.";

    [Theory]
    [InlineData("/LifeCalculator", "/LifeCalculator", "Life Calculator", LifeCalculator)]
    [InlineData("/ChartRandomizer", "/ChartRandomizer", "Chart Randomizer", ChartRandomizer)]
    [InlineData("/chartrandomizer", "/ChartRandomizer", "Chart Randomizer", ChartRandomizer)]
    [InlineData("/Leaderboards", "/Leaderboards", "Leaderboards", Leaderboards)]
    [InlineData("/Leaderboards/Rankings", "/Leaderboards/Rankings", "Leaderboards: Rankings — Leaderboards", Leaderboards)]
    [InlineData("/Leaderboards/Challenges", "/Leaderboards/Challenges", "Weekly & Daily — Leaderboards", Leaderboards)]
    [InlineData("/Leaderboards/Numbers", "/Leaderboards/Numbers", "By the Numbers — Leaderboards", Leaderboards)]
    [InlineData("/leaderboards/howitscounted", "/Leaderboards/HowItsCounted", "How It's Counted — Leaderboards", Leaderboards)]
    [Trait("Verifies", "SEO-019")]
    [Trait("Verifies", "SEO-004")]
    [Trait("Verifies", "SEO-003")]
    public async Task TheTwoToolsAndTheLeaderboardsPagesNameThemselvesInAnyLetterCase(string path,
        string canonical, string title, string description)
    {
        _toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);

        var head = await Resolve(MixEnum.Phoenix2, path);

        Assert.Equal(new StaticHeadModel(title, description, null, $"https://piuscores.arroweclip.se{canonical}"), head);
    }

    [Theory]
    [Trait("Verifies", "DAILY-015")]
    [Trait("Verifies", "WEEKPAGE-003")]
    [InlineData(MixEnum.Phoenix2, MixEnum.Phoenix2, true, "Daily")]
    [InlineData(MixEnum.Rise, MixEnum.Rise, false, "Hardest single")]
    [InlineData(MixEnum.XX, MixEnum.Phoenix, false, "Hardest single")]
    public async Task WeeklyChartsHeadHasTheNumberOfChartsAndTodaysJacketOrElseTheFirstOfTheWeeksOrder(MixEnum viewed, MixEnum board, bool hasDaily, string pictured)
    {
        Chart On(string song, ChartType type, int level) => new(Guid.NewGuid(), board, new Song(song, SongType.Arcade, new Uri($"https://example.invalid/{song}.png"), TimeSpan.FromMinutes(2), "Artist", null),
            type, level, board, null, null);
        var (coOp, easy, hardDouble, hardSingle, daily) = (On("Co-op", ChartType.CoOp, 3), On("Easy", ChartType.Single, 12), On("Hardest double", ChartType.Double, 25), On("Hardest single", ChartType.Single, 25), On("Daily", ChartType.Single, 9));
        var gone = Guid.NewGuid();
        EmptyCatalogs();
        Catalog(board, coOp, easy, hardDouble, hardSingle, daily);
        _mediator.Setup(m => m.Send(new GetWeeklyChartsQuery(board), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { gone, coOp.Id, easy.Id, hardDouble.Id, hardSingle.Id }.Select(id => new WeeklyTournamentChart(id, DateTimeOffset.MaxValue)).ToArray());
        _mediator.Setup(m => m.Send(new GetDailyStepQuery(board), It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasDaily ? new DailyStepBoard(daily.Id, DateTimeOffset.MinValue, false, DateTimeOffset.MaxValue) : null);

        var head = await Resolve(viewed, "/WeeklyCharts");

        Assert.Equal(new StaticHeadModel("Weekly Charts",
            "5 Pump It Up challenge charts this week, a daily chart with live standings, and the monthly PUMBILITY board.",
            $"https://example.invalid/{pictured}.png", "https://piuscores.arroweclip.se/WeeklyCharts"), head);
    }

    [Fact]
    [Trait("Verifies", "DAILY-015")]
    public async Task BeforeTheFirstDrawWeeklyChartsHeadHasNoPicture()
    {
        EmptyCatalogs();
        _mediator.Setup(m => m.Send(It.IsAny<GetWeeklyChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<WeeklyTournamentChart>());

        var head = await Resolve(MixEnum.RiseArcade, "/WeeklyCharts");

        Assert.Null(head!.OgImage);
        Assert.StartsWith("0 Pump It Up challenge charts this week", head.Description);
    }

    [Theory]
    [InlineData("/LifeCalculator/")]
    [InlineData("/ChartRandomizer/")]
    [InlineData("/ChartRandomizer/6b1f3c1e-5a53-4f0b-9f0e-0d8d6f0f7a11")]
    [InlineData("/Leaderboards/")]
    [InlineData("/Leaderboards/Rankings/")]
    [InlineData("/Leaderboards/Numbers/Arrows")]
    [InlineData("/Leaderboards/Nonsense")]
    [Trait("Verifies", "SEO-004")]
    public async Task AnAddressBesideThosePagesKeepsTheBareHead(string path)
    {
        _toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);

        Assert.Null(await Resolve(MixEnum.Phoenix2, path));
    }

    [Theory]
    [InlineData("/Leaderboards")]
    [InlineData("/Leaderboards/Rankings")]
    [Trait("Verifies", "TOGGLE-002")]
    public async Task WhileTheLeaderboardsAreHiddenTheirAddressesHaveNoHead(string path)
    {
        _toggles.Set(FeatureToggle.Leaderboards, FeatureState.SemiDark);

        Assert.Null(await Resolve(MixEnum.Phoenix2, path));
    }

    private void TierLists(MixEnum mix, params (string Song, ChartType Type, int Level, TierListCategory Tier)[] folder)
    {
        var charts = folder.Select(f => ChartSlugsTests.BuildChart(Guid.NewGuid(), f.Song, mix, f.Level, f.Type)).ToArray();
        Catalog(mix, charts);
        _mediator.Setup(m => m.Send(new GetChartScoringLevelsQuery(mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        _mediator.Setup(m => m.Send(It.Is<GetBlendedTierListQuery>(q => q.Mix == mix && q.Lens == "Pass" && !q.Personalized),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(charts
                .Select((c, i) => new SongTierListEntry("Final", c.Id, folder[i].Tier, i)).ToArray(), false));
    }

    [Theory]
    [InlineData("/TierLists/Single/20")]
    [InlineData("/tierlists/single/20/")]
    [Trait("Verifies", "SEO-017")]
    [Trait("Verifies", "SEO-004")]
    public async Task AFoldersHeadNamesItsThreeEasiestAndItsThreeHardest(string path)
    {
        TierLists(MixEnum.Phoenix2,
            ("Vacuum", ChartType.Single, 20, TierListCategory.Unrecorded),
            ("Loki", ChartType.Single, 20, TierListCategory.Underrated),
            ("Altale", ChartType.Single, 20, TierListCategory.Overrated),
            ("Digitalis", ChartType.Single, 20, TierListCategory.Overrated),
            ("8 6", ChartType.Single, 20, TierListCategory.VeryEasy),
            ("Conflict", ChartType.Single, 20, TierListCategory.Medium),
            ("Log In", ChartType.Single, 20, TierListCategory.Hard),
            ("Poseidon", ChartType.Single, 20, TierListCategory.VeryHard));

        var head = (await Resolve(MixEnum.Phoenix2, path))!;

        Assert.Equal("S20 Tier List — Phoenix 2", head.Title);
        Assert.Equal(
            "8 S20 charts on Phoenix 2, sorted by how hard they are to pass. Easiest: Altale, Digitalis, 8 6. Hardest: Loki, Poseidon, Log In.",
            head.Description);
        Assert.Equal("https://piuscores.arroweclip.se/TierLists/Single/20", head.Canonical);
        Assert.Null(head.OgImage);
    }

    [Fact]
    [Trait("Verifies", "SEO-017")]
    public async Task AFolderWithFewerThanSixRatedChartsNamesNone()
    {
        TierLists(MixEnum.Phoenix2, Enumerable.Range(0, 5)
            .Select(i => ($"Song {i}", ChartType.CoOp, 3, TierListCategory.Medium))
            .Append(("Vacuum", ChartType.CoOp, 3, TierListCategory.Unrecorded)).ToArray());

        var head = (await Resolve(MixEnum.Phoenix2, "/TierLists/CoOp/3"))!;

        Assert.Equal("CoOp ×3 Tier List — Phoenix 2", head.Title);
        Assert.Equal("6 CoOp ×3 charts on Phoenix 2, sorted by how hard they are to pass.", head.Description);
    }

    [Fact]
    [Trait("Verifies", "SEO-017")]
    public async Task TheFoldersOwnPageIsNamedForTheMixInView()
    {
        TierLists(MixEnum.Phoenix, ("Conflict", ChartType.Double, 22, TierListCategory.Medium));

        var head = (await Resolve(MixEnum.Phoenix, "/TierLists"))!;

        Assert.Equal("Tier Lists — Phoenix", head.Title);
        Assert.Equal("Every level on Phoenix, its charts sorted from the easiest to the hardest.", head.Description);
        Assert.Equal("https://piuscores.arroweclip.se/TierLists", head.Canonical);
    }

    [Theory]
    [InlineData(MixEnum.XX, "/TierLists")]
    [InlineData(MixEnum.XX, "/TierLists/Single/20")]
    [InlineData(MixEnum.Phoenix2, "/TierLists/Single/21")]
    [InlineData(MixEnum.Phoenix2, "/TierLists/Double/20")]
    [InlineData(MixEnum.Phoenix2, "/TierLists/Banana/20")]
    [InlineData(MixEnum.Phoenix2, "/TierLists/Single")]
    [InlineData(MixEnum.Phoenix2, "/TierLists/Single/20/Breakdown")]
    [Trait("Verifies", "SEO-004")]
    public async Task WhereThereIsNoPlainListThereIsNoHeadOfItsOwn(MixEnum mix, string path)
    {
        TierLists(mix, ("Conflict", ChartType.Single, 20, TierListCategory.Medium));

        Assert.Null(await Resolve(mix, path));
    }

    private void Catalog(MixEnum mix, params Chart[] charts)
    {
        _mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
    }

    private void EmptyCatalogs()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
    }

    private void Verdicts(params ChartVerdictFacet[] facets)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartVerdictQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(facets);
    }

    private static Chart Chart(Guid id, MixEnum mix, int level)
    {
        return ChartSlugsTests.BuildChart(id, "Iolite Sky", mix, level, ChartType.Double);
    }

    private Task<StaticHeadModel?> Resolve(MixEnum mix, string path)
    {
        return Build().Resolve(new PathString(path), mix, CancellationToken.None);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "/Charts/phoenix/iolite-sky/d20", 21, MixEnum.Phoenix2)]
    [InlineData(MixEnum.Phoenix, "/Charts/phoenix/iolite-sky/d20", 20, MixEnum.Phoenix)]
    [InlineData(MixEnum.XX, "/Charts/phoenix/iolite-sky/d20", 20, MixEnum.Phoenix)]
    [InlineData(MixEnum.XX, "/Charts/phoenix-2/iolite-sky/d21", 21, MixEnum.Phoenix2)]
    [Trait("Verifies", "SEO-005")]
    [Trait("Verifies", "SEO-006")]
    public async Task AChartsHeadIsReadFromTheMixInViewElseFromTheMixItsAddressNames(MixEnum inView, string path,
        int level, MixEnum shown)
    {
        EmptyCatalogs();
        foreach (var chart in ChartSlugsTests.WithTheirHomes(Chart(_chartId, MixEnum.Phoenix, 20), Chart(_chartId, MixEnum.Phoenix2, 21)))
            Catalog(chart.Mix, chart);
        Verdicts();
        _mediator.Setup(m => m.Send(new GetChartVerdictQuery(_chartId, shown), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartVerdictFacet[] { new PopulationVerdict(147, 0.94) });

        var head = await Resolve(inView, path);

        Assert.Equal($"Iolite Sky D{level}", head!.Title);
        Assert.Contains("94% pass rate over 147 scores.", head.Description);
        Assert.Contains($"for Iolite Sky D{level} by", head.Description);
        Assert.Equal("https://piuscores.arroweclip.se/Charts/phoenix/iolite-sky/d20", head.Canonical);
    }

    [Fact]
    [Trait("Verifies", "SEO-005")]
    public async Task AnOldMixesChartIsTitledWithTheLevelItsPageShowsNotTheNewestMixs()
    {
        EmptyCatalogs();
        Catalog(MixEnum.Zero, ChartSlugsTests.BuildChart(_chartId, "Mr. Fire Fighter", MixEnum.Zero, 6, ChartType.Single)
            with { OriginalMix = MixEnum.Zero });
        Catalog(MixEnum.XX, ChartSlugsTests.BuildChart(_chartId, "Mr. Fire Fighter", MixEnum.XX, 7, ChartType.Single)
            with { OriginalMix = MixEnum.Zero });
        Verdicts();

        var head = await Resolve(MixEnum.Phoenix2, "/Charts/zero/mr-fire-fighter/s6");

        Assert.Equal("Mr. Fire Fighter S6", head!.Title);
        Assert.Equal("https://piuscores.arroweclip.se/Charts/zero/mr-fire-fighter/s6", head.Canonical);
    }

    [Fact]
    [Trait("Verifies", "SEO-006")]
    public async Task ARerateIsNamedInTheDescriptionWithTheMixItMovedFrom()
    {
        EmptyCatalogs();
        Catalog(MixEnum.Phoenix2, Chart(_chartId, MixEnum.Phoenix2, 21));
        Verdicts(new HistoryVerdict(MixEnum.XX, new[]
        {
            new MixLevelRecord(MixEnum.XX, 20),
            new MixLevelRecord(MixEnum.Phoenix, 20),
            new MixLevelRecord(MixEnum.Phoenix2, 21)
        }));

        var head = await Resolve(MixEnum.Phoenix2, "/Charts/phoenix-2/iolite-sky/d21");

        Assert.NotNull(head);
        Assert.Contains("Rerated from D20 in Phoenix.", head!.Description);
    }

    [Fact]
    [Trait("Verifies", "SEO-006")]
    public async Task TheRerateComparesAgainstThePreviousMixNotTheDebut()
    {
        EmptyCatalogs();
        Catalog(MixEnum.Phoenix2, Chart(_chartId, MixEnum.Phoenix2, 22));
        Verdicts(new HistoryVerdict(MixEnum.XX, new[]
        {
            new MixLevelRecord(MixEnum.XX, 19),
            new MixLevelRecord(MixEnum.Phoenix, 21),
            new MixLevelRecord(MixEnum.Phoenix2, 22)
        }));

        var head = await Resolve(MixEnum.Phoenix2, "/Charts/phoenix-2/iolite-sky/d22");

        Assert.Contains("Rerated from D21 in Phoenix.", head!.Description);
        Assert.DoesNotContain("D19", head.Description);
    }

    [Fact]
    [Trait("Verifies", "SEO-006")]
    public async Task AChartThatHeldItsLevelSaysNothingAboutRerates()
    {
        EmptyCatalogs();
        Catalog(MixEnum.Phoenix2, Chart(_chartId, MixEnum.Phoenix2, 20));
        Verdicts(new HistoryVerdict(MixEnum.XX, new[]
        {
            new MixLevelRecord(MixEnum.XX, 20),
            new MixLevelRecord(MixEnum.Phoenix, 20),
            new MixLevelRecord(MixEnum.Phoenix2, 20)
        }));

        var head = await Resolve(MixEnum.Phoenix2, "/Charts/phoenix-2/iolite-sky/d20");

        Assert.DoesNotContain("Rerated", head!.Description);
    }

    [Fact]
    [Trait("Verifies", "SEO-006")]
    public async Task ADebutingChartHasNoPreviousMixToCompareAgainst()
    {
        EmptyCatalogs();
        Catalog(MixEnum.Phoenix2, Chart(_chartId, MixEnum.Phoenix2, 21));
        Verdicts(new HistoryVerdict(MixEnum.Phoenix2, new[]
        {
            new MixLevelRecord(MixEnum.Phoenix2, 21)
        }));

        var head = await Resolve(MixEnum.Phoenix2, "/Charts/phoenix-2/iolite-sky/d21");

        Assert.DoesNotContain("Rerated", head!.Description);
    }

    [Fact]
    [Trait("Verifies", "SEO-006")]
    public async Task AChartWithNoHistoryFacetStillGetsItsOrdinaryDescription()
    {
        EmptyCatalogs();
        Catalog(MixEnum.Phoenix2, Chart(_chartId, MixEnum.Phoenix2, 21));
        Verdicts();

        var head = await Resolve(MixEnum.Phoenix2, "/Charts/phoenix-2/iolite-sky/d21");

        Assert.NotNull(head);
        Assert.Contains("Iolite Sky D21", head!.Description);
        Assert.DoesNotContain("Rerated", head.Description);
    }

    [Theory]
    [InlineData("/Charts")]
    [InlineData("/charts/")]
    [Trait("Verifies", "SEO-018")]
    [Trait("Verifies", "SEO-003")]
    public async Task TheChartListsHeadCountsTheMixsSongsOnceInAnyLetterCaseAndItsCharts(string path)
    {
        EmptyCatalogs();
        Catalog(MixEnum.Phoenix2, Enumerable.Range(0, 1230).Select(i => Named($"Song {i % 408}"))
            .Append(Named("Can-can ~Orpheus in the Party Mix~")).Append(Named("Can-Can ~Orpheus in The Party Mix~"))
            .Append(Named("Allegro Con Fuoco")).Append(Named("Allegro Con Fuoco")).ToArray());
        using var leaving = new CancellationTokenSource();

        var head = await Build().Resolve(path, MixEnum.Phoenix2, leaving.Token);

        Assert.Equal(new StaticHeadModel("Song List and Charts — Phoenix 2",
            "Every chart on Phoenix 2: 410 songs and 1,234 charts. Search by song, artist, step artist, level, BPM or skill.",
            null, "https://piuscores.arroweclip.se/Charts"), head);
        _mediator.Verify(m => m.Send(new GetChartsQuery(MixEnum.Phoenix2), CancellationToken.None), Times.Once);
        _mediator.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "SEO-018")]
    [Trait("Verifies", "CHLIST-009")]
    public async Task WithTheNewListItsHeadNamesTheMixAndCountsItsCharts()
    {
        EmptyCatalogs();
        Catalog(MixEnum.Prex3, Enumerable.Range(0, 1234).Select(i => Named($"Song {i % 408}")).ToArray());
        _toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);

        Assert.Equal(new StaticHeadModel("Charts on The Prex 3",
            "1,234 charts on The Prex 3, with levels, step artists, BPM and each mix they were on.",
            null, "https://piuscores.arroweclip.se/Charts"), await Build().Resolve("/Charts", MixEnum.Prex3, CancellationToken.None));
    }

    private static Chart Named(string song)
    {
        return ChartSlugsTests.BuildChart(Guid.NewGuid(), song, MixEnum.Phoenix2, 20, ChartType.Single);
    }

    [Theory]
    [InlineData("/Charts/phoenix-2")]
    [InlineData("/Charts/phoenix-2/iolite-sky")]
    [InlineData("/Charts/phoenix-2/iolite-sky/d21/more")]
    [Trait("Verifies", "SEO-004")]
    public async Task APathUnderTheChartListThatIsNoChartPageHasNoHeadOfItsOwn(string path)
    {
        EmptyCatalogs();
        Catalog(MixEnum.Phoenix2, Chart(_chartId, MixEnum.Phoenix2, 21));

        Assert.Null(await Resolve(MixEnum.Phoenix2, path));
    }

    private async Task<string> DescriptionOfPopTheTrack(Bpm? bpm, int? notes, params ChartVerdictFacet[] facets)
    {
        EmptyCatalogs();
        Catalog(MixEnum.Phoenix2, new Chart(_chartId, MixEnum.Phoenix,
            new Song("Pop The Track", SongType.Arcade, new Uri("https://example.invalid/x.png"),
                TimeSpan.FromMinutes(2), "J-Mi & Midi-D Ft. Hanna Stockzell", bpm),
            ChartType.Double, 20, MixEnum.Phoenix2, null, notes));
        Verdicts(facets);

        return (await Resolve(MixEnum.Phoenix2, "/Charts/phoenix-2/pop-the-track/d20"))!.Description;
    }

    [Fact]
    [Trait("Verifies", "SEO-006")]
    public async Task TheDescriptionLeadsWithTheChartsNumbers()
    {
        var description = await DescriptionOfPopTheTrack(Bpm.From(160), 924, new PopulationVerdict(147, 0.94));

        Assert.Equal(
            "160 BPM, 924 notes, 94% pass rate over 147 scores. Difficulty, stats and leaderboard for Pop The Track D20 by J-Mi & Midi-D Ft. Hanna Stockzell.",
            description);
    }

    [Fact]
    [Trait("Verifies", "SEO-006")]
    public async Task ARerateIsNamedBetweenTheNumbersAndTheChart()
    {
        var description = await DescriptionOfPopTheTrack(Bpm.From(160), 924,
            new HistoryVerdict(MixEnum.Phoenix, new[]
            {
                new MixLevelRecord(MixEnum.Phoenix, 21),
                new MixLevelRecord(MixEnum.Phoenix2, 20)
            }),
            new PopulationVerdict(1204, 0.71));

        Assert.Equal(
            "160 BPM, 924 notes, 71% pass rate over 1,204 scores. Rerated from D21 in Phoenix. Difficulty, stats and leaderboard for Pop The Track D20 by J-Mi & Midi-D Ft. Hanna Stockzell.",
            description);
    }

    [Theory]
    [InlineData(null, null, null, "")]
    [InlineData(null, 0, 0, "")]
    [InlineData(140, null, null, "140 BPM. ")]
    [InlineData(null, 1204, null, "1,204 notes. ")]
    [InlineData(null, null, 1, "94% pass rate over 1 score. ")]
    [InlineData(140, 924, null, "140 BPM, 924 notes. ")]
    [InlineData(140, null, 147, "140 BPM, 94% pass rate over 147 scores. ")]
    [InlineData(null, 924, 147, "924 notes, 94% pass rate over 147 scores. ")]
    [Trait("Verifies", "SEO-006")]
    public async Task WhatAChartDoesNotHaveIsLeftOutOfItsDescription(int? bpm, int? notes, int? scores, string numbers)
    {
        var description = await DescriptionOfPopTheTrack(bpm is { } tempo ? Bpm.From(tempo) : (Bpm?)null, notes,
            scores is { } count ? new ChartVerdictFacet[] { new PopulationVerdict(count, 0.94) } : Array.Empty<ChartVerdictFacet>());

        Assert.Equal(
            $"{numbers}Difficulty, stats and leaderboard for Pop The Track D20 by J-Mi & Midi-D Ft. Hanna Stockzell.",
            description);
    }

    [Fact]
    [Trait("Verifies", "SEO-006")]
    public async Task ABpmThatVariesReadsAsItsSlowestAndItsFastest()
    {
        var description = await DescriptionOfPopTheTrack(Bpm.From(87.5m, 175), null);

        Assert.StartsWith("87.5–175 BPM. Difficulty, stats", description);
    }
}
