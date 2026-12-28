using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Contracts;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Dtos;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class OfficialCensusTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 2, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    [Trait("Verifies", "CHECK-008")]
    [Trait("Verifies", "IMPMAP-016")]
    public async Task EveryBucketTheSiteOffersIsReadAndTheAggregatesAreNot()
    {
        var api = Api(MixEnum.Phoenix2,
            Buckets("", "17", "18", "27over", "10over", "coop"),
            passes: new Dictionary<string, int> { ["17"] = 5, ["18"] = 3, ["27over"] = 0, ["coop"] = 2 });

        var census = await Client(api).GetOfficialCensus(MixEnum.Phoenix2, UserId, "sid", CancellationToken.None);

        Assert.Equal(new[] { "17", "18", "27over", "coop" }, census.Buckets.Keys.OrderBy(k => k).ToArray());
        Assert.Equal(10, census.TotalPasses);
        api.Verify(a => a.GetPlayData(MixEnum.Phoenix2, It.IsAny<HttpClient>(), "10over",
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CHECK-008")]
    [Trait("Verifies", "IMPMAP-016")]
    public async Task PhoenixRecoversSubTenFromTheBestScoreTotalItsPlayDataPageRefusesToBreakDown()
    {
        var api = Api(MixEnum.Phoenix,
            Buckets("", "10", "18", "27over", "10over", "coop"),
            passes: new Dictionary<string, int> { ["10"] = 127, ["18"] = 366, ["27over"] = 0, ["coop"] = 50 },
            bestScoreTotal: 618);

        var census = await Client(api).GetOfficialCensus(MixEnum.Phoenix, UserId, "sid", CancellationToken.None);

        Assert.Equal(75, census.For("sub10").Passes);
        Assert.Equal(618, census.TotalPasses);
    }

    [Fact]
    [Trait("Verifies", "CHECK-008")]
    [Trait("Verifies", "IMPMAP-016")]
    public async Task Phoenix2SkipsTheBestScoreRequestBecauseItBucketsEveryLevel()
    {
        var api = Api(MixEnum.Phoenix2,
            Buckets("", "1", "9", "17", "27over", "10over", "coop"),
            passes: new Dictionary<string, int> { ["1"] = 1, ["9"] = 1, ["17"] = 5 });

        var census = await Client(api).GetOfficialCensus(MixEnum.Phoenix2, UserId, "sid", CancellationToken.None);

        Assert.False(census.Buckets.ContainsKey("sub10"));
        api.Verify(a => a.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<HttpClient>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CHECK-008")]
    public async Task ABestScoreTotalThatDoesNotExceedTheBucketsAddsNoResidual()
    {
        var api = Api(MixEnum.Phoenix,
            Buckets("", "10", "27over", "10over", "coop"),
            passes: new Dictionary<string, int> { ["10"] = 100 },
            bestScoreTotal: 100);

        var census = await Client(api).GetOfficialCensus(MixEnum.Phoenix, UserId, "sid", CancellationToken.None);

        Assert.False(census.Buckets.ContainsKey("sub10"));
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-016")]
    public async Task ThePumbilityHeadlineComesFromTheLivePoolPageNotTheRankingBoard()
    {
        var api = Api(MixEnum.Phoenix, Buckets("", "18"),
            passes: new Dictionary<string, int> { ["18"] = 1 }, bestScoreTotal: 1, pumbility: 64466);

        var census = await Client(api).GetOfficialCensus(MixEnum.Phoenix, UserId, "sid", CancellationToken.None);

        Assert.Equal(64466, census.Pumbility);
        api.Verify(a => a.GetPumbilityRankings(It.IsAny<MixEnum>(), It.IsAny<ChartType?>(), It.IsAny<int>(),
            It.IsAny<HttpClient>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CHECK-014")]
    public async Task ProgressIsReportedSoALongCensusDoesNotLookStalled()
    {
        var mediator = new Mock<IMediator>();
        var api = Api(MixEnum.Phoenix2, Buckets("", "17", "18"),
            passes: new Dictionary<string, int> { ["17"] = 5, ["18"] = 3 });

        await Client(api, mediator).GetOfficialCensus(MixEnum.Phoenix2, UserId, "sid", CancellationToken.None);

        mediator.Verify(m => m.Publish(
            It.Is<ImportStatusUpdatedEvent>(e => e.UserId == UserId && e.Mix == MixEnum.Phoenix2),
            It.IsAny<CancellationToken>()), Times.AtLeast(2));
    }

    [Fact]
    public async Task TheCensusNeverReadsOurStoredScores()
    {
        var scores = new Mock<IScoreReader>(MockBehavior.Strict);
        var api = Api(MixEnum.Phoenix2, Buckets("", "17"),
            passes: new Dictionary<string, int> { ["17"] = 5 });

        await Client(api, scores: scores).GetOfficialCensus(MixEnum.Phoenix2, UserId, "sid", CancellationToken.None);

        scores.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-015")]
    public async Task AnUnknownBadgeOnThePumbilityPageMirrorsItselfHome()
    {
        var api = Api(MixEnum.Phoenix2, Buckets("", "17"),
            passes: new Dictionary<string, int> { ["17"] = 1 });
        var source = new Uri("https://piugame.com/l_img/pumbility/pumbility_03.png");
        api.Setup(a => a.GetPumbility(MixEnum.Phoenix2, It.IsAny<HttpClient>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PiuGameGetPumbilityResult { Total = 11_050, BadgeIndex = 3, BadgeImageUrl = source });
        var upload = UploadKnowing(exists: false);

        await Client(api, fileUpload: upload).GetOfficialCensus(MixEnum.Phoenix2, UserId, "sid",
            CancellationToken.None);

        upload.Verify(u => u.CopyFromSource(source, "/pumbility/p2/pumbility_03.png",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-015")]
    public async Task ABadgeAlreadyMirroredIsLeftAlone()
    {
        var api = Api(MixEnum.Phoenix2, Buckets("", "17"),
            passes: new Dictionary<string, int> { ["17"] = 1 });
        api.Setup(a => a.GetPumbility(MixEnum.Phoenix2, It.IsAny<HttpClient>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PiuGameGetPumbilityResult
            {
                Total = 17_602.69, BadgeIndex = 24,
                BadgeImageUrl = new Uri("https://piugame.com/l_img/pumbility/pumbility_24.png")
            });
        var upload = UploadKnowing(exists: true);

        await Client(api, fileUpload: upload).GetOfficialCensus(MixEnum.Phoenix2, UserId, "sid",
            CancellationToken.None);

        upload.Verify(u => u.CopyFromSource(It.IsAny<Uri>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-015")]
    public async Task APageWithNoBadgeMirrorsNothing()
    {
        var api = Api(MixEnum.Phoenix, Buckets("", "10", "18"),
            passes: new Dictionary<string, int> { ["10"] = 1, ["18"] = 1 }, bestScoreTotal: 2);
        var upload = new Mock<IFileUploadClient>(MockBehavior.Strict);

        await Client(api, fileUpload: upload).GetOfficialCensus(MixEnum.Phoenix, UserId, "sid",
            CancellationToken.None);

        upload.VerifyNoOtherCalls();
    }

    private static Mock<IFileUploadClient> UploadKnowing(bool exists)
    {
        var upload = new Mock<IFileUploadClient>();
        var mirrored = new Uri("https://piuimages.arroweclip.se/pumbility/p2/known.png");
        upload.Setup(u => u.DoesFileExist(It.IsAny<string>(), out mirrored, It.IsAny<CancellationToken>()))
            .ReturnsAsync(exists);
        return upload;
    }

    private static string[] Buckets(params string[] buckets)
    {
        return buckets;
    }

    [Fact]
    [Trait("Verifies", "CHECK-014")]
    public async Task CountingSaysWhichLevelItReadsAndOfHowMany()
    {
        var mediator = new Mock<IMediator>();
        var api = Api(MixEnum.Phoenix2, Buckets("", "17", "18", "coop"), passes: new Dictionary<string, int>());

        await Client(api, mediator).GetOfficialCensus(MixEnum.Phoenix2, UserId, "sid", CancellationToken.None);

        Assert.Equal(new[] { (0, 0), (1, 3), (2, 3), (3, 3), (3, 3) },
            StepsIn(mediator).Select(step => (step?.Level ?? 0, step?.Levels ?? 0)));
    }

    [Theory]
    [InlineData(true, "17", "18")]
    [InlineData(false, "")]
    [Trait("Verifies", "CHECK-014")]
    public async Task ReadingOnSaysThePageCountedOverEveryLevel(bool isARepair, params string[] levels)
    {
        var mediator = new Mock<IMediator>();
        var api = Api(MixEnum.Phoenix2, levels, passes: new Dictionary<string, int>());
        api.Setup(a => a.GetBestScores(MixEnum.Phoenix2, It.IsAny<HttpClient>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>(), It.IsAny<string?>()))
            .ReturnsAsync((MixEnum _, HttpClient _, int page, CancellationToken _, string? level) =>
                new PiuGameGetBestScoresResult
                {
                    Scores = page > 2
                        ? []
                        : [new PiuGameGetBestScoresResult.ScoreDto { SongName = $"{level} {page}" }]
                });

        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetEnglishLookup("ko-KR", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Name, Name>());

        await Client(api, mediator, charts: charts.Object).GetBestScoresIn(MixEnum.Phoenix2, UserId, "sid", levels, false,
            CancellationToken.None);

        Assert.Equal(Enumerable.Range(1, levels.Length * 3), StepsIn(mediator).Select(step => step!.Page!.Value));
        Assert.All(StepsIn(mediator), step => Assert.Equal(!isARepair, step!.IsOfEveryPage));
    }

    private static ImportStep?[] StepsIn(Mock<IMediator> mediator)
    {
        return mediator.Invocations.Select(call => call.Arguments[0]).OfType<ImportStatusUpdatedEvent>()
            .Select(news => news.Step).ToArray();
    }

    private static Mock<IPiuGameApi> Api(MixEnum mix, string[] buckets, IReadOnlyDictionary<string, int> passes,
        int? bestScoreTotal = null, double pumbility = 0)
    {
        var api = new Mock<IPiuGameApi>();
        api.Setup(a => a.ClientForSid(It.IsAny<MixEnum>(), It.IsAny<string>())).Returns(new HttpClient());
        api.Setup(a => a.GetPlayData(mix, It.IsAny<HttpClient>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, HttpClient _, string bucket, CancellationToken _) =>
                new PiuGameGetPlayDataResult
                {
                    Bucket = bucket,
                    Passes = passes.TryGetValue(bucket, out var count) ? count : 0,
                    Buckets = buckets
                });
        api.Setup(a => a.GetBestScores(mix, It.IsAny<HttpClient>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PiuGameGetBestScoresResult { TotalCharts = bestScoreTotal });
        api.Setup(a => a.GetPumbility(mix, It.IsAny<HttpClient>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PiuGameGetPumbilityResult { Total = pumbility });
        return api;
    }

    private static OfficialSiteClient Client(Mock<IPiuGameApi> api, Mock<IMediator>? mediator = null,
        Mock<IScoreReader>? scores = null, Mock<IFileUploadClient>? fileUpload = null,
        IChartRepository? charts = null)
    {
        return new OfficialSiteClient(api.Object, charts ?? Mock.Of<IChartRepository>(),
            NullLogger<OfficialSiteClient>.Instance, (mediator ?? new Mock<IMediator>()).Object,
            Mock.Of<ICurrentUserAccessor>(), (scores ?? new Mock<IScoreReader>()).Object,
            (fileUpload ?? new Mock<IFileUploadClient>()).Object, Mock.Of<IBus>(), FakeDateTime.At(Now).Object,
            Mock.Of<IDailyStepReader>(), Options.Create(new PiuGameConfiguration()));
    }
}
