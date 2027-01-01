using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Contracts;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Dtos;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class OfficialSiteClientTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 4, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetAccountIdentityThrowsInvalidCredentialsWhenTheSiteServesItsLoginPage()
    {
        var piuGame = ArrangeSessionWithAccountData(MixEnum.Phoenix, new PiuGameGetAccountDataResult
        {
            AccountName = "INVALID",
            ImageUrl = new Uri("/notset", UriKind.Relative),
            RequiresLogin = true
        });
        var client = BuildClient(piuGame);

        await Assert.ThrowsAsync<InvalidCredentialException>(() =>
            client.GetAccountIdentity(MixEnum.Phoenix, "user", "pass", CancellationToken.None));
    }

    [Fact]
    public async Task GetAccountIdentityThrowsNoGameAccountAssociatedWhenAuthenticatedButProfileless()
    {
        var piuGame = ArrangeSessionWithAccountData(MixEnum.Phoenix2, new PiuGameGetAccountDataResult
        {
            AccountName = "INVALID",
            ImageUrl = new Uri("/notset", UriKind.Relative),
            RequiresLogin = false
        });
        var client = BuildClient(piuGame);

        await Assert.ThrowsAsync<NoGameAccountAssociatedException>(() =>
            client.GetAccountIdentity(MixEnum.Phoenix2, "user", "pass", CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-003")]
    public async Task GetAccountDataThrowsNoGameAccountAssociatedWhenAuthenticatedButProfileless()
    {
        var piuGame = ArrangeSessionWithAccountData(MixEnum.Phoenix2, new PiuGameGetAccountDataResult
        {
            AccountName = "INVALID",
            ImageUrl = new Uri("/notset", UriKind.Relative),
            RequiresLogin = false
        });
        var client = BuildClient(piuGame);

        await Assert.ThrowsAsync<NoGameAccountAssociatedException>(() =>
            client.GetAccountData(MixEnum.Phoenix2, "sid123", null, CancellationToken.None));
    }

    [Theory]
    [InlineData("https://phoenix.piugame.com/data/avatar_img/9516a7cc69a1b2b86c6a3541283ca495.png?v=20250923184201",
        "https://piuimages.arroweclip.se/avatars/9516a7cc69a1b2b86c6a3541283ca495.png")]
    [InlineData("https://piugame.com/data/avatar_img2/33ecd96b847c0f8433ca999e63ba6c75.png?v=20260701144004",
        "https://piuimages.arroweclip.se/avatars/p2/33ecd96b847c0f8433ca999e63ba6c75.png")]
    public async Task AvatarsMirrorIntoAFolderPerSourceDirectory(string source, string expected)
    {
        var piuGame = ArrangeSessionWithAccountData(MixEnum.Phoenix2, new PiuGameGetAccountDataResult
        {
            AccountName = "BYEOL#3627",
            ImageUrl = new Uri(source)
        });
        piuGame.Setup(p => p.GetCards(It.IsAny<MixEnum>(), It.IsAny<HttpClient>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<GameCardRecord>());
        var upload = new Mock<IFileUploadClient>();
        var unmirrored = new Uri("https://piuimages.arroweclip.se/avatars/never.png");
        upload.Setup(u => u.DoesFileExist(It.IsAny<string>(), out unmirrored, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        upload.Setup(u => u.CopyFromSource(It.IsAny<Uri>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Uri _, string path, CancellationToken _) =>
                new Uri("https://piuimages.arroweclip.se" + path));
        var client = BuildClient(piuGame, fileUpload: upload.Object);

        var identity = await client.GetAccountIdentity(MixEnum.Phoenix2, "user", "pass", CancellationToken.None);

        Assert.Equal(expected, identity.ProfileImage?.ToString());
        upload.Verify(u => u.CopyFromSource(new Uri(source), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-003")]
    public async Task ThePersonalImportMirrorsThePhoenix2Avatar()
    {
        var piuGame = ArrangeSessionWithAccountData(MixEnum.Phoenix2, new PiuGameGetAccountDataResult
        {
            AccountName = "DRMURLOC#7251",
            ImageUrl = new Uri(
                "https://piugame.com/data/avatar_img2/33ecd96b847c0f8433ca999e63ba6c75.png?v=20260701144004"),
            TitleEntries = Array.Empty<PiuGameGetAccountDataResult.TitleEntry>()
        });
        var upload = new Mock<IFileUploadClient>();
        var unmirrored = new Uri("https://piuimages.arroweclip.se/avatars/never.png");
        upload.Setup(u => u.DoesFileExist(It.IsAny<string>(), out unmirrored, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        upload.Setup(u => u.CopyFromSource(It.IsAny<Uri>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Uri _, string path, CancellationToken _) =>
                new Uri("https://piuimages.arroweclip.se" + path));
        var client = BuildClient(piuGame, fileUpload: upload.Object);

        var data = await client.GetAccountData(MixEnum.Phoenix2, "sid123", null, CancellationToken.None);

        Assert.Equal("https://piuimages.arroweclip.se/avatars/p2/33ecd96b847c0f8433ca999e63ba6c75.png",
            data.AvatarUrl?.ToString());
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-003")]
    public async Task AnUnrecognizableAvatarUrlKeepsWhateverThePlayerHas()
    {
        var piuGame = ArrangeSessionWithAccountData(MixEnum.Phoenix2, new PiuGameGetAccountDataResult
        {
            AccountName = "BYEOL#3627",
            ImageUrl = new Uri("https://piugame.com/data/avatar_img2/")
        });
        piuGame.Setup(p => p.GetCards(It.IsAny<MixEnum>(), It.IsAny<HttpClient>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<GameCardRecord>());
        var upload = new Mock<IFileUploadClient>();
        var client = BuildClient(piuGame, fileUpload: upload.Object);

        var identity = await client.GetAccountIdentity(MixEnum.Phoenix2, "user", "pass", CancellationToken.None);

        Assert.Null(identity.ProfileImage);
        upload.Verify(u => u.CopyFromSource(It.IsAny<Uri>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static Mock<IPiuGameApi> ArrangeSessionWithAccountData(MixEnum mix,
        PiuGameGetAccountDataResult accountData)
    {
        var piuGame = new Mock<IPiuGameApi>();
        piuGame.Setup(p => p.GetSessionId(mix, "user", "pass", It.IsAny<CancellationToken>()))
            .ReturnsAsync((new HttpClient(), "sid123"));
        piuGame.Setup(p => p.ClientForSid(mix, It.IsAny<string>())).Returns(new HttpClient());
        piuGame.Setup(p => p.GetAccountData(mix, It.IsAny<HttpClient>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(accountData);
        return piuGame;
    }

    [Fact]
    [Trait("Verifies", "SWEEP-004")]
    public async Task Phoenix2RatingBoardsComeFromTheThreePumbilityTabsWithCentsIntact()
    {
        var piuGame = new Mock<IPiuGameApi>();
        piuGame.Setup(p => p.GetSessionId(MixEnum.Phoenix2, "svc", "hunter2", It.IsAny<CancellationToken>()))
            .ReturnsAsync((new HttpClient(), "sid123"));
        piuGame.Setup(p => p.GetPumbilityRankings(MixEnum.Phoenix2, It.IsAny<ChartType?>(), 1,
                It.IsAny<HttpClient>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, ChartType? tab, int _, HttpClient _, CancellationToken _) =>
                new PiuGameGetPumbilityRankingResult
                {
                    IsEnd = true,
                    Entries = new[]
                    {
                        new PiuGameGetPumbilityRankingResult.Entry
                            { ProfileName = $"BYEOL#3627{tab}", Pumbility = 17418.45 },
                        new PiuGameGetPumbilityRankingResult.Entry
                            { ProfileName = $"JYUNG#5351{tab}", Pumbility = 16032.26 }
                    }
                });
        var client = BuildClient(piuGame, serviceUsername: "svc", servicePassword: "hunter2");

        var entries = (await client.GetRatingBoards(MixEnum.Phoenix2, CancellationToken.None)).ToArray();

        Assert.Equal(6, entries.Length);
        Assert.Equal(new[] { "PUMBILITY", "PUMBILITY Singles", "PUMBILITY Doubles" },
            entries.Select(e => e.BoardName).Distinct().ToArray());
        Assert.Equal(17418.45m, entries.First(e => e.BoardName == "PUMBILITY").Value);
        piuGame.Verify(p => p.GetSessionId(MixEnum.Phoenix2, "svc", "hunter2", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task EverySignInOfTheImportSetsTheAccountToEnglishBeforeItReadsAnything()
    {
        var (piuGame, asked, session) = (new Mock<IPiuGameApi>(MockBehavior.Strict), new List<string>(), new HttpClient());
        piuGame.Setup(p => p.GetSessionId(MixEnum.Phoenix2, "svc", "hunter2", It.IsAny<CancellationToken>())).Callback(() => asked.Add("sign in")).ReturnsAsync((session, "sid123"));
        piuGame.Setup(p => p.SetLanguage(MixEnum.Phoenix2, session, "en", It.IsAny<CancellationToken>())).Callback(() => asked.Add("English")).Returns(Task.CompletedTask);
        piuGame.Setup(p => p.GetPumbilityRankings(MixEnum.Phoenix2, It.IsAny<ChartType?>(), It.IsAny<int>(), session, It.IsAny<CancellationToken>())).Callback(() => asked.Add("read")).ReturnsAsync(new PiuGameGetPumbilityRankingResult { IsEnd = true });
        piuGame.Setup(p => p.Get20AboveSongs(MixEnum.Phoenix2, 1, It.IsAny<CancellationToken>(), session, "")).Callback(() => asked.Add("read")).ReturnsAsync(new PiuGameGetSongsResult { IsEnd = true });
        piuGame.Setup(p => p.GetChartPopularityLeaderboard(MixEnum.Phoenix2, 0, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>(), session)).Callback(() => asked.Add("read")).ReturnsAsync(new PiuGameGetChartPopularityLeaderboardResult());
        var client = BuildClient(piuGame, serviceUsername: "svc", servicePassword: "hunter2");

        await client.GetRatingBoards(MixEnum.Phoenix2, CancellationToken.None);
        await foreach (var _ in client.GetOfficialChartBoards(MixEnum.Phoenix2, CancellationToken.None))
        {
        }

        await client.GetOfficialChartLeaderboardEntries(MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(["sign in", "English", "read", "read", "read", "sign in", "English", "read", "sign in", "English", "read"], asked);
    }

    [Theory]
    [InlineData("is refused")]
    [InlineData("gets no answer")]
    [InlineData("hangs")]
    [Trait("Verifies", "SWEEP-009")]
    public async Task TheImportReadsOnWhenTheLanguageCall(string ends)
    {
        var client = BuildClient(APhoenix2SiteWhoseLanguageCall(cancelled => ends switch
        {
            "is refused" => Task.FromException(new HttpRequestException("500")), "gets no answer" => Task.FromException(new TaskCanceledException()), _ => Task.Delay(Timeout.Infinite, cancelled)
        }), serviceUsername: "svc", servicePassword: "hunter2");

        var boards = await client.GetRatingBoards(MixEnum.Phoenix2, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(20));

        Assert.Equal(3, boards.Count());
    }

    [Fact]
    [Trait("Verifies", "SWEEP-009")]
    public async Task AnImportThatIsCalledOffDuringTheLanguageCallStops()
    {
        using var cancelling = new CancellationTokenSource();
        var client = BuildClient(APhoenix2SiteWhoseLanguageCall(cancelled =>
        {
            cancelling.Cancel();
            return Task.FromCanceled(cancelled);
        }), serviceUsername: "svc", servicePassword: "hunter2");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetRatingBoards(MixEnum.Phoenix2, cancelling.Token));
    }

    [Fact]
    [Trait("Verifies", "SWEEP-007")]
    public async Task AListOfBoardsInKoreanStopsTheImportBeforeItReadsABoard()
    {
        var piuGame = APhoenix2SiteWhoseLanguageCall(_ => Task.CompletedTask);
        piuGame.Setup(p => p.Get20AboveSongs(MixEnum.Phoenix2, 1, It.IsAny<CancellationToken>(), It.IsAny<HttpClient?>(), "")).ReturnsAsync(new PiuGameGetSongsResult
        {
            Language = "ko", IsEnd = true, Results = [new PiuGameGetSongsResult.SongDto { Id = "1", Name = "스카이폴", Type = "Single", Difficulty = 20 }]
        });
        var client = BuildClient(piuGame, serviceUsername: "svc", servicePassword: "hunter2");

        var stopped = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await foreach (var _ in client.GetOfficialChartBoards(MixEnum.Phoenix2, CancellationToken.None)) Assert.Fail("A board was read.");
        });

        Assert.Equal("PIUGAME sent its list of boards in Korean, so no song on it can be found in the catalog. Set the service account's language to English and run the import again.", stopped.Message);
    }

    private static Mock<IPiuGameApi> APhoenix2SiteWhoseLanguageCall(Func<CancellationToken, Task> call)
    {
        var piuGame = new Mock<IPiuGameApi>();
        piuGame.Setup(p => p.GetSessionId(MixEnum.Phoenix2, "svc", "hunter2", It.IsAny<CancellationToken>())).ReturnsAsync((new HttpClient(), "sid123"));
        piuGame.Setup(p => p.SetLanguage(MixEnum.Phoenix2, It.IsAny<HttpClient>(), "en", It.IsAny<CancellationToken>())).Returns((MixEnum _, HttpClient _, string _, CancellationToken cancelled) => call(cancelled));
        piuGame.Setup(p => p.GetPumbilityRankings(MixEnum.Phoenix2, It.IsAny<ChartType?>(), 1, It.IsAny<HttpClient?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PiuGameGetPumbilityRankingResult { IsEnd = true, Entries = [new PiuGameGetPumbilityRankingResult.Entry { ProfileName = "PLAYERONE#1234", Pumbility = 17418.45 }] });
        return piuGame;
    }

    [Fact]
    [Trait("Verifies", "SWEEP-009")]
    public async Task Phoenix2RatingBoardsWithoutServiceCredentialsFailLoudly()
    {
        var piuGame = new Mock<IPiuGameApi>();
        var client = BuildClient(piuGame);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            client.GetRatingBoards(MixEnum.Phoenix2, CancellationToken.None));

        Assert.Contains("PiuGame:ServiceUsername", exception.Message);
        piuGame.Verify(p => p.GetSessionId(It.IsAny<MixEnum>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "POPULAR-002")]
    [Trait("Verifies", "SWEEP-009")]
    public async Task Phoenix2PopularityRidesTheServiceSession()
    {
        var piuGame = new Mock<IPiuGameApi>();
        var session = new HttpClient();
        piuGame.Setup(p => p.GetSessionId(MixEnum.Phoenix2, "svc", "hunter2", It.IsAny<CancellationToken>()))
            .ReturnsAsync((session, "sid123"));
        piuGame.Setup(p => p.GetChartPopularityLeaderboard(MixEnum.Phoenix2, It.IsAny<int>(),
                It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>(), It.IsAny<HttpClient?>()))
            .ReturnsAsync(new PiuGameGetChartPopularityLeaderboardResult
            {
                Entries = Array.Empty<PiuGameGetChartPopularityLeaderboardResult.Entry>()
            });
        var client = BuildClient(piuGame, serviceUsername: "svc", servicePassword: "hunter2");

        await client.GetOfficialChartLeaderboardEntries(MixEnum.Phoenix2, CancellationToken.None);

        piuGame.Verify(p => p.GetChartPopularityLeaderboard(MixEnum.Phoenix2, It.IsAny<int>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>(), session), Times.AtLeastOnce);
    }

    [Fact]
    [Trait("Verifies", "POPULAR-002")]
    [Trait("Verifies", "SWEEP-009")]
    public async Task PhoenixPopularityStaysAnonymous()
    {
        var piuGame = new Mock<IPiuGameApi>();
        piuGame.Setup(p => p.GetChartPopularityLeaderboard(MixEnum.Phoenix, It.IsAny<int>(),
                It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>(), It.IsAny<HttpClient?>()))
            .ReturnsAsync(new PiuGameGetChartPopularityLeaderboardResult
            {
                Entries = Array.Empty<PiuGameGetChartPopularityLeaderboardResult.Entry>()
            });
        var client = BuildClient(piuGame);

        await client.GetOfficialChartLeaderboardEntries(MixEnum.Phoenix, CancellationToken.None);

        piuGame.Verify(p => p.GetChartPopularityLeaderboard(MixEnum.Phoenix, It.IsAny<int>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>(), null), Times.AtLeastOnce);
        piuGame.Verify(p => p.GetSessionId(It.IsAny<MixEnum>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "POPULAR-002")]
    public async Task PopularityWalkContinuesPastUnparseableTilesAndStopsOnAShortPage()
    {
        var piuGame = new Mock<IPiuGameApi>();
        piuGame.Setup(p => p.GetChartPopularityLeaderboard(MixEnum.Phoenix, 0,
                It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>(), It.IsAny<HttpClient?>()))
            .ReturnsAsync(new PiuGameGetChartPopularityLeaderboardResult
            {
                Entries = Array.Empty<PiuGameGetChartPopularityLeaderboardResult.Entry>(),
                RawRowCount = 50
            });
        piuGame.Setup(p => p.GetChartPopularityLeaderboard(MixEnum.Phoenix, 50,
                It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>(), It.IsAny<HttpClient?>()))
            .ReturnsAsync(new PiuGameGetChartPopularityLeaderboardResult
            {
                Entries = Array.Empty<PiuGameGetChartPopularityLeaderboardResult.Entry>(),
                RawRowCount = 30
            });
        var client = BuildClient(piuGame);

        await client.GetOfficialChartLeaderboardEntries(MixEnum.Phoenix, CancellationToken.None);

        piuGame.Verify(p => p.GetChartPopularityLeaderboard(MixEnum.Phoenix, 50,
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>(), It.IsAny<HttpClient?>()), Times.Once);
        piuGame.Verify(p => p.GetChartPopularityLeaderboard(MixEnum.Phoenix, It.IsAny<int>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>(), It.IsAny<HttpClient?>()),
            Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "SWEEP-004")]
    public async Task PhoenixRatingBoardsAreThePumbilityBoardPlusThePerLevelLists()
    {
        var piuGame = PhoenixRatingBoardApi();
        var client = BuildClient(piuGame);

        var entries = (await client.GetRatingBoards(MixEnum.Phoenix, CancellationToken.None)).ToArray();

        Assert.Equal(new[] { "PUMBILITY", "S20" }, entries.Select(e => e.BoardName).ToArray());
        Assert.Equal(102362m, entries[0].Value);
        Assert.Equal(12345m, entries[1].Value);
        piuGame.Verify(p => p.GetSessionId(It.IsAny<MixEnum>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-004")]
    public async Task PhoenixAsksForTheAllTabOnly()
    {
        var piuGame = PhoenixRatingBoardApi();
        var client = BuildClient(piuGame);

        await client.GetRatingBoards(MixEnum.Phoenix, CancellationToken.None);

        piuGame.Verify(p => p.GetPumbilityRankings(MixEnum.Phoenix, null, It.IsAny<int>(),
            It.IsAny<HttpClient?>(), It.IsAny<CancellationToken>()), Times.Once);
        piuGame.Verify(p => p.GetPumbilityRankings(MixEnum.Phoenix, It.IsNotNull<ChartType?>(), It.IsAny<int>(),
            It.IsAny<HttpClient?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Mock<IPiuGameApi> PhoenixRatingBoardApi()
    {
        var piuGame = new Mock<IPiuGameApi>();
        piuGame.Setup(p => p.GetPumbilityRankings(MixEnum.Phoenix, It.IsAny<ChartType?>(), It.IsAny<int>(),
                It.IsAny<HttpClient?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PiuGameGetPumbilityRankingResult
            {
                IsEnd = true,
                Entries = new[]
                {
                    new PiuGameGetPumbilityRankingResult.Entry { ProfileName = "FEFEMZ#1489", Pumbility = 102362 }
                }
            });
        piuGame.Setup(p => p.GetLeaderboards(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PiuGameGetLeaderboardListResult
            {
                Entries = new[] { new PiuGameGetLeaderboardListResult.Entry { Id = "S20", Name = "S20" } }
            });
        piuGame.Setup(p => p.GetLeaderboard(MixEnum.Phoenix, "S20", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PiuGameGetLeaderboardResult
            {
                Entries = new[]
                    { new PiuGameGetLeaderboardResult.Entry { ProfileName = "BYEOL#3627", Rating = 12345 } }
            });
        return piuGame;
    }

    private static OfficialSiteClient BuildClient(Mock<IPiuGameApi> piuGame, string? serviceUsername = null,
        string? servicePassword = null, IFileUploadClient? fileUpload = null)
    {
        return new OfficialSiteClient(piuGame.Object, Mock.Of<IChartRepository>(),
            NullLogger<OfficialSiteClient>.Instance, Mock.Of<IMediator>(), Mock.Of<ICurrentUserAccessor>(),
            Mock.Of<IScoreReader>(), fileUpload ?? Mock.Of<IFileUploadClient>(),
            Mock.Of<IBus>(), FakeDateTime.At(Now).Object, Mock.Of<IDailyStepReader>(),
            Options.Create(new PiuGameConfiguration
            {
                ServiceUsername = serviceUsername,
                ServicePassword = servicePassword,
                LanguageLimitMilliseconds = 50
            }));
    }

    private static readonly Guid ImportUserId = Guid.NewGuid();
    private static readonly DateTimeOffset T0 = new(2026, 7, 17, 23, 0, 0, TimeSpan.FromHours(9));

    [Fact]
    [Trait("Verifies", "IMPMAP-002")]
    [Trait("Verifies", "IMPORT-006")]
    public async Task AScrapeThatNamesAnotherCardSwitchesToItFirst()
    {
        var h = new ImportHarness();
        h.GivenBestScorePage(1);

        await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card2",
            includeBroken: false, maxPages: null, CancellationToken.None);

        h.Api.Verify(a => a.SetCard(MixEnum.Phoenix2, h.Session, "card2", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [Trait("Verifies", "IMPMAP-002")]
    [Trait("Verifies", "IMPORT-006")]
    [Trait("Verifies", "QUICKREC-009")]
    public async Task AScrapeThatNamesNoCardReadsTheActiveOneAndSwitchesNothing(string? cardId)
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Only").WithNoteCount(100).Build());
        var card = Card(chart, 950000, T0);
        h.GivenBestScorePage(1, card);
        h.GivenBestScorePage(2, card);

        var results = (await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", cardId,
            includeBroken: false, maxPages: null, CancellationToken.None)).Bests.ToArray();

        Assert.Single(results);
        h.Api.Verify(a => a.SetCard(It.IsAny<MixEnum>(), It.IsAny<HttpClient>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-002")]
    public async Task AccountDataForANamedCardSwitchesToItFirst()
    {
        var h = new ImportHarness();

        await h.Client.GetAccountData(MixEnum.Phoenix2, "sid", "card2", CancellationToken.None);

        h.Api.Verify(a => a.SetCard(MixEnum.Phoenix2, h.Session, "card2", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [Trait("Verifies", "IMPMAP-002")]
    public async Task AccountDataThatNamesNoCardReadsTheActiveOneAndSwitchesNothing(string? cardId)
    {
        var h = new ImportHarness();

        var data = await h.Client.GetAccountData(MixEnum.Phoenix2, "sid", cardId, CancellationToken.None);

        Assert.Equal("TAG", data.AccountName.ToString());
        h.Api.Verify(a => a.SetCard(It.IsAny<MixEnum>(), It.IsAny<HttpClient>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("Dual Racing")]
    [InlineData("듀얼 레이싱")]
    [Trait("Verifies", "IMPMAP-006")]
    public async Task ADualRacingCoOpCardThatLostItsBracketsFindsItsChart(string read)
    {
        var h = new ImportHarness();
        var coOp = h.GivenChart(new ChartBuilder().WithSongName("Dual Racing <RED vs BLUE>").WithMix(MixEnum.Phoenix2)
            .WithType(ChartType.CoOp).WithLevel(2).WithNoteCount(null).Build());
        var card = Card(coOp, 978147, T0);
        card.SongName = read;
        var play = Play(coOp, 978147, T0, perfects: 3000, greats: 300, goods: 40, bads: 10, misses: 2);
        play.SongName = read;
        h.GivenBestScorePage(1, card);
        h.GivenBestScorePage(2);
        h.GivenRecentScores(play);

        var scrape = await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: false, maxPages: null, CancellationToken.None);

        var best = Assert.Single(scrape.Bests);
        Assert.Equal(coOp.Id, best.Chart.Id);
        Assert.Equal(978147, (int)best.Score);
        Assert.Equal(coOp.Id, Assert.Single(scrape.Plays).ChartId);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-009")]
    public async Task DatedWalkPagesPastAlreadyHeldChartsToReachABuriedUpscore()
    {
        var h = new ImportHarness();
        for (var i = 1; i <= 4; i++)
        {
            var chart = h.GivenChart(new ChartBuilder().WithSongName($"Held{i}").WithNoteCount(100).Build());
            h.GivenStoredBest(chart, 950000);
            h.GivenBestScorePage(i, Card(chart, 950000, T0.AddMinutes(-i)));
        }

        var upscored = h.GivenChart(new ChartBuilder().WithSongName("Upscored").WithNoteCount(100).Build());
        h.GivenStoredBest(upscored, 900000);
        h.GivenBestScorePage(5, Card(upscored, 990000, T0.AddHours(-99)));
        h.GivenBestScorePage(6);

        var results = (await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: false, maxPages: null, CancellationToken.None)).Bests.ToArray();

        Assert.Contains(results, r => r.Chart.Id == upscored.Id && (int)r.Score == 990000);
        h.Api.Verify(a => a.GetBestScores(MixEnum.Phoenix2, It.IsAny<HttpClient>(), 5, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [Trait("Verifies", "SESSIMP-004")]
    public async Task EveryPageItReadsIsSaidByItsNumber(MixEnum mix)
    {
        var h = new ImportHarness();
        for (var page = 1; page <= 3; page++)
        {
            var chart = h.GivenChart(new ChartBuilder().WithSongName($"Song {page}").WithNoteCount(100).Build());
            h.GivenBestScorePage(page, maxPage: 3, Card(chart, 950000, mix == MixEnum.Phoenix ? null : T0.AddMinutes(-page)));
        }

        h.GivenBestScorePage(4, maxPage: 3);

        await h.Client.GetRecordedScores(mix, ImportUserId, "sid", "card1", includeBroken: false, maxPages: 1, CancellationToken.None);

        Assert.Equal(new[] { 1, 2, 3 }, h.Heard.Select(news => news.Step?.Page).OfType<int>().Take(3));
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-009")]
    public async Task DatedWalkStopsAfterAWindowOfPagesWithNoNewBest()
    {
        var h = new ImportHarness();
        for (var i = 1; i <= 5; i++)
        {
            var chart = h.GivenChart(new ChartBuilder().WithSongName($"Held{i}").WithNoteCount(100).Build());
            h.GivenStoredBest(chart, 950000);
            h.GivenBestScorePage(i, Card(chart, 950000, T0.AddMinutes(-i)));
        }

        var beyond = h.GivenChart(new ChartBuilder().WithSongName("Beyond").WithNoteCount(100).Build());
        h.GivenStoredBest(beyond, 900000);
        h.GivenBestScorePage(6, Card(beyond, 999000, T0.AddHours(-99)));

        var results = (await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: false, maxPages: null, CancellationToken.None)).Bests.ToArray();

        Assert.DoesNotContain(results, r => r.Chart.Id == beyond.Id);
        h.Api.Verify(a => a.GetBestScores(MixEnum.Phoenix2, It.IsAny<HttpClient>(), 6, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-009")]
    public async Task DatedWalkStopsWhenTheSiteClampsToTheSamePage()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Only").WithNoteCount(100).Build());
        var card = Card(chart, 950000, T0);
        h.GivenBestScorePage(1, card);
        h.GivenBestScorePage(2, card);

        var results = (await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: false, maxPages: null, CancellationToken.None)).Bests.ToArray();

        Assert.Single(results);
        h.Api.Verify(a => a.GetBestScores(MixEnum.Phoenix2, It.IsAny<HttpClient>(), 3, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BEST-008")]
    [Trait("Verifies", "IMPMAP-008")]
    public async Task BrokenBestsHonorTheIncludeBrokenOptIn()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Chimera").WithType(ChartType.Double)
            .WithLevel(26).WithNoteCount(51).Build());
        var brokenCard = Card(chart, 250000, T0, plate: null, isBroken: true);
        h.GivenBestScorePage(1, brokenCard);
        h.GivenBestScorePage(2, brokenCard);

        var without = (await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: false, maxPages: null, CancellationToken.None)).Bests.ToArray();
        var withBroken = (await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: true, maxPages: null, CancellationToken.None)).Bests.ToArray();

        Assert.Empty(without);
        var saved = Assert.Single(withBroken);
        Assert.True(saved.IsBroken);
        Assert.Null(saved.Plate);
        Assert.Equal(250000, (int)saved.Score);
        Assert.Equal(T0, saved.RecordedAt);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-008")]
    public async Task AZeroScoringBrokenBestIsDroppedEvenWhenBrokenBestsAreOptedIn()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Chimera").WithType(ChartType.Double)
            .WithLevel(26).WithNoteCount(51).Build());
        var walkOff = Card(chart, 0, T0, plate: null, isBroken: true);
        h.GivenBestScorePage(1, walkOff);
        h.GivenBestScorePage(2, walkOff);

        var scrape = await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: true, maxPages: null, CancellationToken.None);

        Assert.Empty(scrape.Bests);
        Assert.Empty(scrape.Plays);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-011")]
    public async Task RecentPlayMatchingTheSavedBestAttributesItsJudgements()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("ALiVE").WithType(ChartType.Double)
            .WithLevel(21).WithNoteCount(1130).Build());
        var bestCard = Card(chart, 978147, T0);
        h.GivenBestScorePage(1, bestCard);
        h.GivenBestScorePage(2, bestCard);
        h.GivenRecentScores(
            Play(chart, 978147, T0, perfects: 1100, greats: 14, goods: 1, bads: 1, misses: 14),
            Play(chart, 960000, T0.AddMinutes(-10), perfects: 1000, greats: 60, goods: 30, bads: 20, misses: 20));

        var results = (await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: false, maxPages: null, CancellationToken.None)).Bests.ToArray();

        var saved = Assert.Single(results);
        Assert.Equal(new JudgementCounts(1100, 14, 1, 1, 14), saved.Judgements);
        Assert.Equal(T0, saved.RecordedAt);
    }

    [Fact]
    [Trait("Verifies", "BEST-011")]
    [Trait("Verifies", "IMPMAP-011")]
    public async Task TheProducingPlaysOwnTimeBeatsTheBestCardsStamp()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Rush-More").WithType(ChartType.Double)
            .WithLevel(23).WithNoteCount(1000).Build());
        var firstAttempt = T0.AddDays(-2);
        var card = Card(chart, 955291, firstAttempt);
        h.GivenBestScorePage(1, card);
        h.GivenBestScorePage(2, card);
        h.GivenRecentScores(Play(chart, 955291, T0, perfects: 940, greats: 40, goods: 10, bads: 5, misses: 5));

        var saved = Assert.Single((await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: false, maxPages: null, CancellationToken.None)).Bests);

        Assert.Equal(T0, saved.RecordedAt);
        Assert.Equal(new JudgementCounts(940, 40, 10, 5, 5), saved.Judgements);
    }

    [Fact]
    [Trait("Verifies", "BEST-011")]
    [Trait("Verifies", "IMPMAP-011")]
    public async Task ABestTheWindowNoLongerReachesKeepsTheCardsStamp()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Long Ago").WithType(ChartType.Single)
            .WithLevel(18).WithNoteCount(600).Build());
        var cardDate = T0.AddDays(-30);
        var card = Card(chart, 970000, cardDate);
        h.GivenBestScorePage(1, card);
        h.GivenBestScorePage(2, card);

        var saved = Assert.Single((await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: false, maxPages: null, CancellationToken.None)).Bests);

        Assert.Equal(cardDate, saved.RecordedAt);
    }

    [Fact]
    [Trait("Verifies", "BEST-008")]
    [Trait("Verifies", "IMPMAP-011")]
    public async Task AHigherBrokenRecentPlayNeverBecomesAPassingRecord()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Frankenstein").WithType(ChartType.Single)
            .WithLevel(22).WithNoteCount(1000).Build());
        h.GivenBestScorePage(1);
        h.GivenBestScorePage(2);
        h.GivenRecentScores(
            Broken(chart, 900000, T0.AddMinutes(-10), perfects: 800, greats: 50, goods: 10, bads: 5, misses: 20),
            Play(chart, 850000, T0, perfects: 700, greats: 200, goods: 50, bads: 30, misses: 20));

        var saved = Assert.Single((await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: true, maxPages: null, CancellationToken.None)).Bests);

        Assert.False(saved.IsBroken);
        Assert.Equal(850000, (int)saved.Score);
        Assert.Equal(PhoenixPlate.FairGame, saved.Plate);
    }

    [Fact]
    [Trait("Verifies", "BEST-008")]
    [Trait("Verifies", "IMPMAP-011")]
    public async Task ABrokenOnlyChartIsFilledInFromRecentPlaysWithoutAPlate()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Never Passed").WithType(ChartType.Double)
            .WithLevel(24).WithNoteCount(800).Build());
        h.GivenBestScorePage(1);
        h.GivenBestScorePage(2);
        h.GivenRecentScores(
            Broken(chart, 410000, T0.AddMinutes(-20), perfects: 300, greats: 20, goods: 5, bads: 2, misses: 9),
            Broken(chart, 620000, T0, perfects: 500, greats: 30, goods: 4, bads: 1, misses: 12));

        var withOptIn = (await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: true, maxPages: null, CancellationToken.None)).Bests.ToArray();
        var without = (await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: false, maxPages: null, CancellationToken.None)).Bests.ToArray();

        Assert.Empty(without);
        var saved = Assert.Single(withOptIn);
        Assert.True(saved.IsBroken);
        Assert.Null(saved.Plate);
        Assert.Equal(620000, (int)saved.Score);
        Assert.Equal(new JudgementCounts(500, 30, 4, 1, 12), saved.Judgements);
    }

    [Fact]
    [Trait("Verifies", "BEST-007")]
    [Trait("Verifies", "IMPMAP-011")]
    public async Task AStageBreakInTheWindowIsAnObservationAndNeverTheBest()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Arcana Force").WithType(ChartType.Double)
            .WithLevel(20).WithNoteCount(1163).Build());
        h.GivenBestScorePage(1);
        h.GivenBestScorePage(2);
        h.GivenRecentScores(
            Broken(chart, 620000, T0.AddMinutes(-20), perfects: 700, greats: 200, goods: 100, bads: 63, misses: 100),
            StageBreak(chart, T0, perfects: 244, greats: 5, goods: 2, bads: 1, misses: 110));

        var scrape = await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: true, maxPages: null, CancellationToken.None);

        var saved = Assert.Single(scrape.Bests);
        Assert.Equal(620000, (int)saved.Score);
        Assert.True(saved.IsBroken);
        Assert.Equal(2, scrape.Plays.Count);
        var stageBreak = Assert.Single(scrape.Plays, p => p.IsStageBroken);
        Assert.Null(stageBreak.Score);
        Assert.True(stageBreak.IsBroken);
        Assert.Equal(T0, stageBreak.PlayedAt);
        Assert.Equal(new JudgementCounts(244, 5, 2, 1, 110), stageBreak.Judgements);
    }

    [Fact]
    [Trait("Verifies", "BEST-007")]
    [Trait("Verifies", "IMPMAP-014")]
    public async Task AWindowOfNothingButStageBreaksSeatsNothingAndAnnouncesNoDailyStep()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("BLAZOR").WithType(ChartType.Double)
            .WithLevel(18).WithNoteCount(888).Build());
        h.GivenDailyStepChart(chart);
        h.GivenBestScorePage(1);
        h.GivenBestScorePage(2);
        h.GivenRecentScores(
            StageBreak(chart, T0.AddMinutes(-5), perfects: 100, greats: 3, goods: 0, bads: 0, misses: 55),
            StageBreak(chart, T0, perfects: 334, greats: 7, goods: 0, bads: 0, misses: 60));

        var scrape = await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: true, maxPages: null, CancellationToken.None);

        Assert.Empty(scrape.Bests);
        Assert.Equal(2, scrape.Plays.Count);
        Assert.All(scrape.Plays, p => Assert.True(p.IsStageBroken));
        h.Bus.Verify(b => b.Publish(It.IsAny<DailyStepScoreObservedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
        h.Charts.Verify(c => c.UpdateNoteCount(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BEST-007")]
    [Trait("Verifies", "IMPMAP-008")]
    public async Task AStageBrokenBestListCardIsJournaledAtItsDateAndSavedNowhere()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Arcana Force").WithType(ChartType.Double)
            .WithLevel(20).WithNoteCount(1163).Build());
        var card = Card(chart, 683059, T0, plate: null, isStageBroken: true);
        h.GivenBestScorePage(1, card);
        h.GivenBestScorePage(2, card);

        var scrape = await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: true, maxPages: null, CancellationToken.None);

        Assert.Empty(scrape.Bests);
        var play = Assert.Single(scrape.Plays);
        Assert.True(play.IsStageBroken);
        Assert.True(play.IsBroken);
        Assert.Null(play.Score);
        Assert.Null(play.Judgements);
        Assert.Equal(chart.Id, play.ChartId);
        Assert.Equal(T0, play.PlayedAt);
    }

    [Fact]
    [Trait("Verifies", "BEST-006")]
    [Trait("Verifies", "IMPMAP-008")]
    public async Task AWalkOffCardIsNeitherSavedNorJournaled()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Chimera").WithType(ChartType.Double)
            .WithLevel(26).WithNoteCount(1000).Build());
        var walkOff = Card(chart, 0, T0, plate: null, isStageBroken: true);
        h.GivenBestScorePage(1, walkOff);
        h.GivenBestScorePage(2, walkOff);

        var scrape = await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: true, maxPages: null, CancellationToken.None);

        Assert.Empty(scrape.Bests);
        Assert.Empty(scrape.Plays);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-011")]
    public async Task AHigherFinishedFailInTheWindowReplacesABrokenCard()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Tropicanic").WithType(ChartType.Double)
            .WithLevel(13).WithNoteCount(500).Build());
        var card = Card(chart, 426227, T0.AddMinutes(-3), plate: null, isBroken: true);
        h.GivenBestScorePage(1, card);
        h.GivenBestScorePage(2, card);
        h.GivenRecentScores(
            Broken(chart, 944503, T0, perfects: 440, greats: 30, goods: 10, bads: 5, misses: 15));

        var saved = Assert.Single((await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: true, maxPages: null, CancellationToken.None)).Bests);

        Assert.True(saved.IsBroken);
        Assert.Equal(944503, (int)saved.Score);
        Assert.Null(saved.Plate);
        Assert.Equal(new JudgementCounts(440, 30, 10, 5, 15), saved.Judgements);
        Assert.Equal(T0, saved.RecordedAt);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-011")]
    public async Task ALowerFinishedFailInTheWindowLeavesTheBrokenCard()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Tropicanic").WithType(ChartType.Double)
            .WithLevel(13).WithNoteCount(500).Build());
        var card = Card(chart, 900000, T0.AddMinutes(-3), plate: null, isBroken: true);
        h.GivenBestScorePage(1, card);
        h.GivenBestScorePage(2, card);
        h.GivenRecentScores(
            Broken(chart, 850000, T0, perfects: 400, greats: 50, goods: 20, bads: 10, misses: 20));

        var saved = Assert.Single((await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: true, maxPages: null, CancellationToken.None)).Bests);

        Assert.Equal(900000, (int)saved.Score);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-011")]
    public async Task APassingCardIsNeverReplacedFromTheWindow()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Steady").WithType(ChartType.Single)
            .WithLevel(18).WithNoteCount(600).Build());
        var card = Card(chart, 900000, T0.AddMinutes(-3));
        h.GivenBestScorePage(1, card);
        h.GivenBestScorePage(2, card);
        h.GivenRecentScores(
            Play(chart, 950000, T0, perfects: 560, greats: 30, goods: 5, bads: 2, misses: 3),
            Broken(chart, 990000, T0.AddMinutes(-1), perfects: 590, greats: 5, goods: 2, bads: 1, misses: 2));

        var saved = Assert.Single((await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: true, maxPages: null, CancellationToken.None)).Bests);

        Assert.False(saved.IsBroken);
        Assert.Equal(900000, (int)saved.Score);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-009")]
    public async Task StageBrokenCardsDoNotKeepTheDatedWalkGoing()
    {
        var h = new ImportHarness();
        for (var i = 1; i <= 5; i++)
        {
            var chart = h.GivenChart(new ChartBuilder().WithSongName($"Break{i}").WithNoteCount(100).Build());
            h.GivenBestScorePage(i, Card(chart, 500000 + i, T0.AddMinutes(-i), plate: null, isStageBroken: true));
        }

        var beyond = h.GivenChart(new ChartBuilder().WithSongName("Beyond").WithNoteCount(100).Build());
        h.GivenBestScorePage(6, Card(beyond, 999000, T0.AddHours(-99)));

        var scrape = await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: true, maxPages: null, CancellationToken.None);

        Assert.Empty(scrape.Bests);
        Assert.Equal(5, scrape.Plays.Count);
        h.Api.Verify(a => a.GetBestScores(MixEnum.Phoenix2, It.IsAny<HttpClient>(), 6, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EveryDatedRecentPlayIsReturnedAsAnObservation()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Three Runs").WithType(ChartType.Single)
            .WithLevel(19).WithNoteCount(600).Build());
        h.GivenBestScorePage(1, Card(chart, 970000, T0));
        h.GivenBestScorePage(2, Card(chart, 970000, T0));
        h.GivenRecentScores(
            Play(chart, 910000, T0.AddMinutes(-20), perfects: 500, greats: 60, goods: 20, bads: 10, misses: 10),
            Broken(chart, 400000, T0.AddMinutes(-10), perfects: 250, greats: 20, goods: 5, bads: 2, misses: 8),
            Play(chart, 970000, T0, perfects: 560, greats: 30, goods: 5, bads: 2, misses: 3));

        var scrape = await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: false, maxPages: null, CancellationToken.None);

        Assert.Equal(3, scrape.Plays.Count);
        Assert.All(scrape.Plays, p => Assert.Equal(chart.Id, p.ChartId));
        Assert.Equal(new[] { 400000, 910000, 970000 },
            scrape.Plays.Select(p => (int)p.Score).OrderBy(x => x).ToArray());
        var saved = Assert.Single(scrape.Bests);
        Assert.Equal(970000, (int)saved.Score);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-009")]
    public async Task ClassicWalkReadsLimitPagesThenHuntsUpscoresReusingTheFirstFetch()
    {
        var h = new ImportHarness();
        var chartA = h.GivenChart(new ChartBuilder().WithSongName("Classic A").WithNoteCount(100).Build());
        var chartB = h.GivenChart(new ChartBuilder().WithSongName("Classic B").WithNoteCount(100).Build());
        h.GivenBestScorePage(1, maxPage: 4, Card(chartA, 950000, recordedAt: null));
        h.GivenBestScorePage(2, maxPage: 4, Card(chartB, 940000, recordedAt: null));
        h.GivenBestScorePage(3, maxPage: 4);
        h.GivenBestScorePage(4, maxPage: 4);

        var results = (await h.Client.GetRecordedScores(MixEnum.Phoenix, ImportUserId, "sid", "card1",
            includeBroken: false, maxPages: 2, CancellationToken.None)).Bests.ToArray();

        Assert.Equal(2, results.Length);
        Assert.All(results, r => Assert.Null(r.RecordedAt));
        h.Api.Verify(a => a.GetBestScores(MixEnum.Phoenix, It.IsAny<HttpClient>(), 1, It.IsAny<CancellationToken>()),
            Times.Once);
        h.Api.Verify(a => a.GetBestScores(MixEnum.Phoenix, It.IsAny<HttpClient>(), 4, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static PiuGameGetBestScoresResult.ScoreDto Card(Chart chart, int score,
        DateTimeOffset? recordedAt, PhoenixPlate? plate = PhoenixPlate.FairGame, bool isBroken = false,
        bool isStageBroken = false)
    {
        return new PiuGameGetBestScoresResult.ScoreDto
        {
            SongName = chart.Song.Name,
            ChartType = chart.Type,
            Level = chart.Level,
            Score = score,
            Plate = plate,
            IsBroken = isBroken || isStageBroken,
            IsStageBroken = isStageBroken,
            RecordedAt = recordedAt
        };
    }

    [Fact]
    [Trait("Verifies", "CATALOG-010")]
    [Trait("Verifies", "IMPMAP-012")]
    public async Task ANoteCountIsOnlyLearnedFromAPassingPlay()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Unknown Notes").Build());
        h.GivenBestScorePage(1, Card(chart, 950000, T0));
        h.GivenBestScorePage(2, Card(chart, 950000, T0));
        h.GivenRecentScores(
            Broken(chart, 300000, T0.AddMinutes(-10), perfects: 300, greats: 10, goods: 0, bads: 0, misses: 5),
            Play(chart, 950000, T0, perfects: 900, greats: 80, goods: 10, bads: 5, misses: 5));

        await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: false, maxPages: null, CancellationToken.None);

        h.Charts.Verify(c => c.UpdateNoteCount(MixEnum.Phoenix2, chart.Id, 1000,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-012")]
    public async Task NoPassingPlayMeansTheNoteCountIsLeftForALaterImport()
    {
        var h = new ImportHarness();
        var chart = h.GivenChart(new ChartBuilder().WithSongName("Only Broken").Build());
        h.GivenBestScorePage(1, Card(chart, 300000, T0, plate: null, isBroken: true));
        h.GivenBestScorePage(2, Card(chart, 300000, T0, plate: null, isBroken: true));
        h.GivenRecentScores(
            Broken(chart, 300000, T0, perfects: 300, greats: 10, goods: 0, bads: 0, misses: 5));

        await h.Client.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, "sid", "card1",
            includeBroken: true, maxPages: null, CancellationToken.None);

        h.Charts.Verify(c => c.UpdateNoteCount(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private static PiuGameGetRecentScoresResult Play(Chart chart, int score,
        DateTimeOffset? recordedAt, int perfects, int greats, int goods, int bads, int misses)
    {
        return new PiuGameGetRecentScoresResult
        {
            SongName = chart.Song.Name,
            ChartType = chart.Type,
            Level = chart.Level,
            Score = score,
            Plate = PhoenixPlate.FairGame,
            NoteCount = perfects + greats + goods + bads + misses,
            IsBroken = false,
            Perfects = perfects,
            Greats = greats,
            Goods = goods,
            Bads = bads,
            Misses = misses,
            RecordedAt = recordedAt
        };
    }

    private static PiuGameGetRecentScoresResult Broken(Chart chart, int score,
        DateTimeOffset? recordedAt, int perfects, int greats, int goods, int bads, int misses)
    {
        var play = Play(chart, score, recordedAt, perfects, greats, goods, bads, misses);
        play.IsBroken = true;
        play.Plate = null;
        return play;
    }

    private static PiuGameGetRecentScoresResult StageBreak(Chart chart, DateTimeOffset? recordedAt,
        int perfects, int greats, int goods, int bads, int misses)
    {
        var play = Play(chart, 0, recordedAt, perfects, greats, goods, bads, misses);
        play.IsBroken = true;
        play.IsStageBroken = true;
        play.Score = null;
        play.Plate = null;
        play.Grade = null;
        return play;
    }

    private sealed class ImportHarness
    {
        private readonly List<Chart> _charts = new();
        private readonly List<ScoreTracker.Domain.Models.RecordedPhoenixScore> _storedBests = new();

        public Mock<IPiuGameApi> Api { get; } = new();
        public Mock<IChartRepository> Charts { get; } = new();
        public Mock<IBus> Bus { get; } = new();
        public Mock<IDailyStepReader> DailyStep { get; } = new();
        public List<ImportStatusUpdatedEvent> Heard { get; } = new();
        public HttpClient Session { get; } = new();
        public OfficialSiteClient Client { get; }

        public ImportHarness()
        {
            Api.Setup(a => a.ClientForSid(It.IsAny<MixEnum>(), It.IsAny<string>())).Returns(Session);
            Api.Setup(a => a.GetCards(It.IsAny<MixEnum>(), Session, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new GameCardRecord("TAG", "card1", true) });
            Api.Setup(a => a.GetAccountData(It.IsAny<MixEnum>(), Session, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PiuGameGetAccountDataResult
                {
                    AccountName = "TAG",
                    ImageUrl = new Uri("https://example.invalid/avatar.png")
                });
            Api.Setup(a => a.GetRecentScores(It.IsAny<MixEnum>(), Session, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<PiuGameGetRecentScoresResult>());
            Charts.Setup(c => c.GetEnglishLookup("ko-KR", It.IsAny<CancellationToken>()))
                .ReturnsAsync((IDictionary<Name, Name>)new Dictionary<Name, Name>());
            Charts.Setup(c => c.GetChartsForSong(It.IsAny<MixEnum>(), It.IsAny<Name>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((MixEnum _, Name name, CancellationToken _) =>
                    _charts.Where(c => c.Song.Name == name).ToArray());
            var scores = new Mock<IScoreReader>();
            scores.Setup(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => _storedBests.ToArray());
            DailyStep.Setup(d => d.GetCurrentChartIds(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<Guid>());
            var mediator = new Mock<IMediator>();
            mediator.Setup(m => m.Publish(It.IsAny<ImportStatusUpdatedEvent>(), It.IsAny<CancellationToken>()))
                .Callback((ImportStatusUpdatedEvent news, CancellationToken _) => Heard.Add(news));
            Client = new OfficialSiteClient(Api.Object, Charts.Object, NullLogger<OfficialSiteClient>.Instance,
                mediator.Object, Mock.Of<ICurrentUserAccessor>(), scores.Object, Mock.Of<IFileUploadClient>(),
                Bus.Object, FakeDateTime.At(T0).Object,
                DailyStep.Object, Options.Create(new PiuGameConfiguration()));
        }

        public void GivenDailyStepChart(Chart chart)
        {
            DailyStep.Setup(d => d.GetCurrentChartIds(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { chart.Id });
        }

        public Chart GivenChart(Chart chart)
        {
            _charts.Add(chart);
            return chart;
        }

        public Chart GivenStoredBest(Chart chart, int score, PhoenixPlate plate = PhoenixPlate.FairGame,
            bool isBroken = false)
        {
            _storedBests.Add(new ScoreTracker.Domain.Models.RecordedPhoenixScore(chart.Id, score, plate, isBroken, T0));
            return chart;
        }

        public void GivenBestScorePage(int page, params PiuGameGetBestScoresResult.ScoreDto[] cards)
        {
            GivenBestScorePage(page, maxPage: 1, cards);
        }

        public void GivenBestScorePage(int page, int maxPage, params PiuGameGetBestScoresResult.ScoreDto[] cards)
        {
            Api.Setup(a => a.GetBestScores(It.IsAny<MixEnum>(), Session, page, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PiuGameGetBestScoresResult { MaxPage = maxPage, Scores = cards });
        }

        public void GivenRecentScores(params PiuGameGetRecentScoresResult[] plays)
        {
            Api.Setup(a => a.GetRecentScores(It.IsAny<MixEnum>(), Session, It.IsAny<CancellationToken>()))
                .ReturnsAsync(plays);
        }
    }
}
