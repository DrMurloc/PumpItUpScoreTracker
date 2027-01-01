using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.OfficialMirror.Infrastructure.Apis;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.SecondaryPorts;
using Xunit;

namespace ScoreTracker.Tests.ApprovalTests;

public sealed class PiuGameApiTests
{
    private static readonly string FixtureRoot = Path.Combine(
        AppContext.BaseDirectory, "ApprovalTests", "PiuGameApi", "Fixtures");

    [Fact]
    [Trait("Verifies", "IMPMAP-007")]
    public async Task GetBestScoresParsesScoresAndMaxPageFromHappyPathFixture()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetBestScores_HappyPath.html"));
        var api = BuildApi(html);

        var result = await api.GetBestScores(MixEnum.Phoenix, HttpClientReturning(html), page: 1,
            CancellationToken.None);

        Assert.Equal(238, result.MaxPage);

        Assert.NotEmpty(result.Scores);
        var first = result.Scores.First();
        Assert.Equal("TRICKL4SH 220", (string)first.SongName);
        Assert.Equal(ChartType.Double, first.ChartType);
        Assert.Equal(20, (int)first.Level);
        Assert.Equal(999231, (int)first.Score);
        Assert.Equal(PhoenixPlate.ExtremeGame, first.Plate);

        var second = result.Scores.Skip(1).First();
        Assert.Equal("Conflict", (string)second.SongName);
        Assert.Equal(ChartType.Single, second.ChartType);
        Assert.Equal(15, (int)second.Level);
        Assert.Equal(850000, (int)second.Score);
        Assert.Equal(PhoenixPlate.TalentedGame, second.Plate);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-007")]
    public async Task GetBestScoresParsesIdenticallyWhenImagesComeFromThePhoenixHost()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetBestScores_PhoenixHost.html"));
        var api = BuildApi(html);

        var result = await api.GetBestScores(MixEnum.Phoenix, HttpClientReturning(html), page: 1,
            CancellationToken.None);

        Assert.Equal(238, result.MaxPage);
        Assert.NotEmpty(result.Scores);

        var first = result.Scores.First();
        Assert.Equal("TRICKL4SH 220", (string)first.SongName);
        Assert.Equal(ChartType.Double, first.ChartType);
        Assert.Equal(20, (int)first.Level);
        Assert.Equal(999231, (int)first.Score);
        Assert.Equal(PhoenixPlate.ExtremeGame, first.Plate);

        var second = result.Scores.Skip(1).First();
        Assert.Equal("Conflict", (string)second.SongName);
        Assert.Equal(ChartType.Single, second.ChartType);
        Assert.Equal(15, (int)second.Level);
        Assert.Equal(850000, (int)second.Score);
        Assert.Equal(PhoenixPlate.TalentedGame, second.Plate);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-007")]
    public async Task GetBestScoresParsesTheRedesignedPhoenix2PageWithDatesAndBrokenBests()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetBestScores_Phoenix2Redesign.html"));
        var api = BuildApi(html);

        var result = await api.GetBestScores(MixEnum.Phoenix2, HttpClientReturning(html), page: 1,
            CancellationToken.None);

        Assert.Equal(1, result.MaxPage);
        Assert.Equal(7, result.Scores.Length);

        var stageBreak = result.Scores[0];
        Assert.Equal("Arcana Force", (string)stageBreak.SongName);
        Assert.Equal(ChartType.Double, stageBreak.ChartType);
        Assert.Equal(20, (int)stageBreak.Level);
        Assert.Equal(683059, (int)stageBreak.Score);
        Assert.True(stageBreak.IsBroken);
        Assert.True(stageBreak.IsStageBroken);
        Assert.Null(stageBreak.Plate);
        Assert.Equal(new DateTimeOffset(2026, 8, 15, 2, 17, 51, TimeSpan.FromHours(9)), stageBreak.RecordedAt);

        var finishedFail = result.Scores[1];
        Assert.Equal("Till the end of time", (string)finishedFail.SongName);
        Assert.Equal(590032, (int)finishedFail.Score);
        Assert.True(finishedFail.IsBroken);
        Assert.False(finishedFail.IsStageBroken);
        Assert.Null(finishedFail.Plate);

        var broken = result.Scores[2];
        Assert.Equal("Chimera", (string)broken.SongName);
        Assert.Equal(ChartType.Double, broken.ChartType);
        Assert.Equal(26, (int)broken.Level);
        Assert.Equal(0, (int)broken.Score);
        Assert.True(broken.IsBroken);
        Assert.True(broken.IsStageBroken);
        Assert.Null(broken.Plate);
        Assert.Equal(new DateTimeOffset(2026, 7, 17, 23, 16, 30, TimeSpan.FromHours(9)), broken.RecordedAt);

        var pass = result.Scores[3];
        Assert.Equal("ALiVE", (string)pass.SongName);
        Assert.Equal(ChartType.Double, pass.ChartType);
        Assert.Equal(21, (int)pass.Level);
        Assert.Equal(978147, (int)pass.Score);
        Assert.False(pass.IsBroken);
        Assert.Equal(PhoenixPlate.FairGame, pass.Plate);
        Assert.Equal(new DateTimeOffset(2026, 7, 17, 23, 15, 58, TimeSpan.FromHours(9)), pass.RecordedAt);

        Assert.Equal(result.Scores.Select(s => s.RecordedAt!.Value).OrderByDescending(d => d),
            result.Scores.Select(s => s.RecordedAt!.Value));
    }

    [Theory]
    [InlineData("Dual Racing <RED vs BLUE>", "Dual Racing")]
    [InlineData("듀얼 레이싱 <레드 vs 블루>", "듀얼 레이싱")]
    [Trait("Verifies", "IMPMAP-006")]
    public async Task ATitleWithUnescapedBracketsIsReadWithoutThem(string printed, string read)
    {
        var best = (await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetBestScores_Phoenix2Redesign.html")))
            .Replace("<p>ALiVE</p>", $"<p>{printed}</p>");
        var recent = (await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetRecentScores_Phoenix2Dated.html")))
            .Replace("<p>ALiVE</p>", $"<p>{printed}</p>");

        var bests = (await BuildApi(best).GetBestScores(MixEnum.Phoenix2, HttpClientReturning(best), page: 1,
            CancellationToken.None)).Scores;
        var plays = (await BuildApi(recent).GetRecentScores(MixEnum.Phoenix2, HttpClientReturning(recent),
            CancellationToken.None)).ToArray();

        Assert.Equal(7, bests.Length);
        Assert.Equal(read, (string)bests[3].SongName);
        Assert.Equal(978147, (int)bests[3].Score);
        Assert.Equal(5, plays.Length);
        Assert.Equal(read, (string)plays[1].SongName);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-010")]
    public async Task GetRecentScoresParsesJudgementCountsAndSavedDates()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetRecentScores_Phoenix2Dated.html"));
        var api = BuildApi(html);

        var result = (await api.GetRecentScores(MixEnum.Phoenix2, HttpClientReturning(html), CancellationToken.None))
            .ToList();

        Assert.Equal(5, result.Count);

        var stageBreak = result[0];
        Assert.Equal("Chimera", (string)stageBreak.SongName);
        Assert.True(stageBreak.IsStageBroken);
        Assert.True(stageBreak.IsBroken);
        Assert.Null(stageBreak.Score);
        Assert.Null(stageBreak.Plate);
        Assert.Null(stageBreak.Grade);
        Assert.Equal(51, stageBreak.Misses);
        Assert.Equal(51, stageBreak.NoteCount);
        Assert.Equal(new DateTimeOffset(2026, 7, 17, 23, 16, 30, TimeSpan.FromHours(9)), stageBreak.RecordedAt);

        var first = result[1];
        Assert.Equal("ALiVE", (string)first.SongName);
        Assert.False(first.IsStageBroken);
        Assert.Equal(978147, (int)first.Score);
        Assert.Equal(1100, first.Perfects);
        Assert.Equal(14, first.Greats);
        Assert.Equal(1, first.Goods);
        Assert.Equal(1, first.Bads);
        Assert.Equal(14, first.Misses);
        Assert.Equal(1130, first.NoteCount);
        Assert.Equal(PhoenixPlate.FairGame, first.Plate);
        Assert.Equal(new DateTimeOffset(2026, 7, 17, 23, 15, 58, TimeSpan.FromHours(9)), first.RecordedAt);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-010")]
    public async Task GetRecentScoresParsesSavedDatesAndJudgementsOnTheClassicCapture()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetRecentScores_HappyPath.html"));
        var api = BuildApi(html);

        var result = (await api.GetRecentScores(MixEnum.Phoenix, HttpClientReturning(html), CancellationToken.None))
            .ToList();

        Assert.NotEmpty(result);
        Assert.All(result, r => Assert.NotNull(r.RecordedAt));
        Assert.Equal(new DateTimeOffset(2026, 5, 6, 5, 3, 46, TimeSpan.FromHours(9)), result[0].RecordedAt);
        Assert.Equal(974, result[0].Perfects);
        Assert.Equal(55, result[0].Misses);
    }

    [Fact]
    public async Task GetRecentScoresKeepsTheGradeTheSiteItselfPrinted()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetRecentScores_HappyPath.html"));
        var api = BuildApi(html);

        var result = (await api.GetRecentScores(MixEnum.Phoenix, HttpClientReturning(html), CancellationToken.None))
            .ToList();

        var broken = Assert.Single(result, r => r.IsBroken && !r.IsStageBroken);
        Assert.Equal(940078, (int)broken.Score!.Value);
        Assert.Equal(PhoenixLetterGrade.AAPlus, broken.Grade);

        var passed = Assert.Single(result, r => !r.IsBroken);
        Assert.Equal(PhoenixLetterGrade.AAAPlus, passed.Grade);

        var stageBreak = Assert.Single(result, r => r.IsStageBroken);
        Assert.Null(stageBreak.Grade);
    }

    [Fact]
    public async Task GetRecentScoresGradesAgreeWithOurPerMixCutoffTable()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetRecentScores_Phoenix2Dated.html"));
        var api = BuildApi(html);

        var result = (await api.GetRecentScores(MixEnum.Phoenix2, HttpClientReturning(html), CancellationToken.None))
            .ToList();

        Assert.All(result.Where(r => !r.IsStageBroken), r =>
        {
            Assert.NotNull(r.Grade);
            Assert.Equal(r.Score!.Value.LetterGradeFor(MixEnum.Phoenix2), r.Grade!.Value);
        });
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("pt-BR")]
    [InlineData("fr-FR")]
    [InlineData("it-IT")]
    [Trait("Verifies", "IMPMAP-010")]
    public async Task GetRecentScoresParsesAllValidEntriesAcrossCultures(string cultureName)
    {
        var previousCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
        try
        {
            var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetRecentScores_HappyPath.html"));
            var stubbedClient = HttpClientReturning(html);
            var api = BuildApi(html);

            var result = (await api.GetRecentScores(MixEnum.Phoenix, stubbedClient, CancellationToken.None)).ToList();

            Assert.Equal(3, result.Count);

            var first = result[0];
            Assert.Equal("TRICKL4SH 220", (string)first.SongName);
            Assert.Equal(ChartType.Double, first.ChartType);
            Assert.Equal(20, (int)first.Level);
            Assert.Equal(940078, (int)first.Score!.Value);
            Assert.Equal(1042, first.NoteCount);
            Assert.True(first.IsBroken);
            Assert.False(first.IsStageBroken);

            Assert.True(result[1].IsStageBroken);
            Assert.True(result[1].IsBroken);
            Assert.Null(result[1].Score);

            var second = result[2];
            Assert.Equal("Appassionata", (string)second.SongName);
            Assert.Equal(ChartType.Double, second.ChartType);
            Assert.Equal(21, (int)second.Level);
            Assert.Equal(965679, (int)second.Score!.Value);
            Assert.Equal(1200, second.NoteCount);
            Assert.False(second.IsBroken);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Fact]
    public async Task GetRecentScoresPreservesKoreanSongNamesFromLocalizedFixture()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetRecentScores_Korean.html"));
        var stubbedClient = HttpClientReturning(html);
        var api = BuildApi(html);

        var result = (await api.GetRecentScores(MixEnum.Phoenix, stubbedClient, CancellationToken.None)).ToList();

        Assert.Equal(3, result.Count);
        Assert.True(result[1].IsStageBroken);

        Assert.Equal("트릭크래쉬 220", (string)result[0].SongName);
        Assert.Equal("열정", (string)result[2].SongName);

        Assert.Equal(ChartType.Double, result[0].ChartType);
        Assert.Equal(20, (int)result[0].Level);
        Assert.Equal(940078, (int)result[0].Score!.Value);
        Assert.Equal(1042, result[0].NoteCount);
        Assert.True(result[0].IsBroken);

        Assert.Equal(ChartType.Double, result[2].ChartType);
        Assert.Equal(21, (int)result[2].Level);
        Assert.Equal(965679, (int)result[2].Score!.Value);
        Assert.Equal(1200, result[2].NoteCount);
        Assert.False(result[2].IsBroken);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("pt-BR")]
    [InlineData("fr-FR")]
    [InlineData("it-IT")]
    [Trait("Verifies", "SWEEP-005")]
    public async Task GetSongLeaderboardParsesEntriesAcrossCultures(string cultureName)
    {
        var previousCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
        try
        {
            var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetSongLeaderboard_HappyPath.html"));
            var stubbedClient = HttpClientReturning(html);
            var api = BuildApi(html);

            var result = await api.GetSongLeaderboard(MixEnum.Phoenix, songId: "any", page: 1,
                CancellationToken.None);

            Assert.Equal(2, result.Results.Length);
            Assert.True(result.IsEnd);
            Assert.Equal(0, result.FailedRows);

            Assert.Equal("Player1#0001", result.Results[0].ProfileName);
            Assert.Equal(987436, result.Results[0].Score);
            Assert.Equal(
                new Uri("https://piugame.com/data/avatar_img/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.png?v=20250923184201"),
                result.Results[0].AvatarUrl);

            Assert.Equal("Player2#0002", result.Results[1].ProfileName);
            Assert.Equal(986895, result.Results[1].Score);
            Assert.Equal(
                new Uri("https://piugame.com/data/avatar_img/bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb.png?v=20250923184201"),
                result.Results[1].AvatarUrl);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Fact]
    [Trait("Verifies", "SWEEP-004")]
    public async Task GetLeaderboardsParsesAllAvailableRatingLeaderboardOptionsFromDropdown()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetLeaderboard_HappyPath.html"));
        var stubbedClient = HttpClientReturning(html);
        var api = BuildApi(html);

        var result = await api.GetLeaderboards(MixEnum.Phoenix, CancellationToken.None);

        Assert.Equal(21, result.Entries.Length);
        Assert.Equal("All", result.Entries[0].Name);
        Assert.Equal("", result.Entries[0].Id);
        Assert.Equal("LEVEL 10", result.Entries[1].Name);
        Assert.Equal("10", result.Entries[1].Id);
        Assert.Equal("LEVEL 26", result.Entries[17].Name);
        Assert.Equal("26", result.Entries[17].Id);
        Assert.Equal("CO-OP", result.Entries[20].Name);
        Assert.Equal("coop", result.Entries[20].Id);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("pt-BR")]
    [InlineData("fr-FR")]
    [InlineData("it-IT")]
    public async Task GetLeaderboardParsesRatingsAcrossCultures(string cultureName)
    {
        var previousCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
        try
        {
            var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetLeaderboard_HappyPath.html"));
            var stubbedClient = HttpClientReturning(html);
            var api = BuildApi(html);

            var result = await api.GetLeaderboard(MixEnum.Phoenix, leaderboardId: "any", CancellationToken.None);

            Assert.Equal(2, result.Entries.Length);
            Assert.Equal("Player1#0001", result.Entries[0].ProfileName);
            Assert.Equal(3088301, result.Entries[0].Rating);
            Assert.Equal("Player2#0002", result.Entries[1].ProfileName);
            Assert.Equal(3086069, result.Entries[1].Rating);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-010")]
    public async Task GetRecentScoresParsesPhoenix2StepballPathsIdentically()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetRecentScores_Phoenix2Host.html"));
        var stubbedClient = HttpClientReturning(html);
        var api = BuildApi(html);

        var result = (await api.GetRecentScores(MixEnum.Phoenix2, stubbedClient, CancellationToken.None)).ToList();

        Assert.Equal(3, result.Count);
        Assert.True(result[1].IsStageBroken);

        Assert.Equal("TRICKL4SH 220", (string)result[0].SongName);
        Assert.Equal(ChartType.Double, result[0].ChartType);
        Assert.Equal(20, (int)result[0].Level);
        Assert.Equal(940078, (int)result[0].Score!.Value);
        Assert.True(result[0].IsBroken);

        Assert.Equal("Appassionata", (string)result[2].SongName);
        Assert.Equal(ChartType.Double, result[2].ChartType);
        Assert.Equal(21, (int)result[2].Level);
        Assert.Equal(965679, (int)result[2].Score!.Value);
        Assert.False(result[2].IsBroken);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-007")]
    public async Task GetBestScoresParsesPhoenix2PathsAndReadsTheUnknownLevelStepballAs29()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetBestScores_Phoenix2Host.html"));
        var api = BuildApi(html);

        var result = await api.GetBestScores(MixEnum.Phoenix2, HttpClientReturning(html), page: 1,
            CancellationToken.None);

        Assert.Equal(238, result.MaxPage);
        Assert.Equal(2, result.Scores.Length);

        var first = result.Scores.First();
        Assert.Equal("TRICKL4SH 220", (string)first.SongName);
        Assert.Equal(ChartType.Double, first.ChartType);
        Assert.Equal(20, (int)first.Level);
        Assert.Equal(999231, (int)first.Score);
        Assert.Equal(PhoenixPlate.ExtremeGame, first.Plate);

        var second = result.Scores.Skip(1).First();
        Assert.Equal("Conflict", (string)second.SongName);
        Assert.Equal(ChartType.Single, second.ChartType);
        Assert.Equal(29, (int)second.Level);
        Assert.Equal(850000, (int)second.Score);
        Assert.Equal(PhoenixPlate.TalentedGame, second.Plate);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-003")]
    public async Task GetAccountDataReportsTheLoginPageAsInvalidRequiringLogin()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetAccountData_LoginPage.html"));
        var api = BuildApi(html);

        var result = await api.GetAccountData(MixEnum.Phoenix, HttpClientReturning(html), CancellationToken.None);

        Assert.Equal("INVALID", (string)result.AccountName);
        Assert.True(result.RequiresLogin);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-003")]
    public async Task GetAccountDataReportsAnAuthenticatedProfilelessPageAsInvalidWithoutLogin()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetAccountData_NoProfile.html"));
        var api = BuildApi(html);

        var result = await api.GetAccountData(MixEnum.Phoenix2, HttpClientReturning(html), CancellationToken.None);

        Assert.Equal("INVALID", (string)result.AccountName);
        Assert.False(result.RequiresLogin);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("pt-BR")]
    [InlineData("fr-FR")]
    [InlineData("it-IT")]
    [Trait("Verifies", "SWEEP-004")]
    public async Task GetPumbilityRankingsParsesEntriesAcrossCultures(string cultureName)
    {
        var previousCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
        try
        {
            var html = await File.ReadAllTextAsync(
                Path.Combine(FixtureRoot, "GetPumbilityRankings_Phoenix2.html"));
            var api = BuildApi(html);

            var result = await api.GetPumbilityRankings(MixEnum.Phoenix2, null, 1, HttpClientReturning(html),
                CancellationToken.None);

            Assert.Equal(2, result.Entries.Length);
            Assert.Equal("BYEOL#3627", result.Entries[0].ProfileName);
            Assert.Equal("BEGINNER", result.Entries[0].Title);
            Assert.Equal(17418.45, result.Entries[0].Pumbility, 2);
            Assert.Equal(
                new Uri(
                    "https://piugame.com/data/avatar_img2/33ecd96b847c0f8433ca999e63ba6c75.png?v=20260701144004"),
                result.Entries[0].AvatarUrl);
            Assert.Equal("JYUNG#5351", result.Entries[1].ProfileName);
            Assert.Equal("[S] ADVANCED LV.3", result.Entries[1].Title);
            Assert.Equal(16032.26, result.Entries[1].Pumbility, 2);
            Assert.DoesNotContain(result.Entries, e => e.ProfileName.StartsWith("DRMURLOC"));
            Assert.False(result.IsEnd);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Fact]
    public async Task GetPumbilityRankingsParsesThePhoenixBoard()
    {
        var html = await File.ReadAllTextAsync(
            Path.Combine(FixtureRoot, "GetPumbilityRankings_Phoenix.html"));
        var api = BuildApi(html);

        var result = await api.GetPumbilityRankings(MixEnum.Phoenix, null, 1, null, CancellationToken.None);

        Assert.Equal(2, result.Entries.Length);
        Assert.Equal("FEFEMZ#1489", result.Entries[0].ProfileName);
        Assert.Equal("PIU STEPMAKER", result.Entries[0].Title);
        Assert.Equal(102362, result.Entries[0].Pumbility, 2);
        Assert.Equal(
            new Uri(
                "https://phoenix.piugame.com/data/avatar_img/9516a7cc69a1b2b86c6a3541283ca495.png?v=20250923184201"),
            result.Entries[0].AvatarUrl);
        Assert.Equal("FRANKEZA#9606", result.Entries[1].ProfileName);
        Assert.Equal(100240, result.Entries[1].Pumbility, 2);
        Assert.True(result.IsEnd);
    }

    [Fact]
    public async Task GetPumbilityRankingsReportsTheLastPage()
    {
        var html = (await File.ReadAllTextAsync(
                Path.Combine(FixtureRoot, "GetPumbilityRankings_Phoenix2.html")))
            .Replace(@"<i class=""xi next""></i>", "")
            .Replace(@"<i class=""xi last""></i>", "");
        var api = BuildApi(html);

        var result = await api.GetPumbilityRankings(MixEnum.Phoenix2, null, 1, HttpClientReturning(html),
            CancellationToken.None);

        Assert.True(result.IsEnd);
        Assert.Equal(2, result.Entries.Length);
    }

    [Theory]
    [InlineData(null, "t=&")]
    [InlineData(ChartType.Single, "t=s&")]
    [InlineData(ChartType.Double, "t=d&")]
    public async Task GetPumbilityRankingsRequestsTheRightTab(ChartType? chartType, string expectedQuery)
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetPumbilityRankings_Phoenix2.html"));
        var api = BuildApi(html);
        var (client, requests) = CapturingHttpClientReturning(html);

        await api.GetPumbilityRankings(MixEnum.Phoenix2, chartType, 3, client, CancellationToken.None);

        var request = Assert.Single(requests);
        Assert.Contains("/leaderboard/pumbility_ranking.php", request.ToString());
        Assert.Contains(expectedQuery, request.Query);
        Assert.Contains("page=3", request.Query);
    }

    [Fact]
    public async Task GetPumbilityRankingsRejectsTabsTheBoardDoesNotHave()
    {
        var api = BuildApi("<html></html>");

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            api.GetPumbilityRankings(MixEnum.Phoenix2, ChartType.CoOp, 1, HttpClientReturning("<html></html>"),
                CancellationToken.None));
    }

    [Fact]
    public async Task GetSongLeaderboardParsesThePhoenix2AvatarHost()
    {
        var html = await File.ReadAllTextAsync(
            Path.Combine(FixtureRoot, "GetSongLeaderboard_Phoenix2Host.html"));
        var api = BuildApi(html);

        var result = await api.GetSongLeaderboard(MixEnum.Phoenix2, songId: "any", page: 1,
            CancellationToken.None);

        Assert.Equal(2, result.Results.Length);
        Assert.Equal("SUNNY#5412", result.Results[0].ProfileName);
        Assert.Equal(996996, result.Results[0].Score);
        Assert.Equal(
            new Uri("https://piugame.com/data/avatar_img2/6ed01094850e66d34aa4831f567363d4.png?v=20260701144004"),
            result.Results[0].AvatarUrl);
        Assert.Equal("JOA#8436", result.Results[1].ProfileName);
        Assert.Equal(995196, result.Results[1].Score);
    }

    [Fact]
    public async Task GetAccountDataParsesThePhoenix2AvatarHost()
    {
        var html = await File.ReadAllTextAsync(
            Path.Combine(FixtureRoot, "GetAccountData_Phoenix2Avatar.html"));
        var api = BuildApi(html);

        var result = await api.GetAccountData(MixEnum.Phoenix2, HttpClientReturning(html), CancellationToken.None);

        Assert.Equal("DRMURLOC", (string)result.AccountName);
        Assert.Equal(
            new Uri("https://piugame.com/data/avatar_img2/33ecd96b847c0f8433ca999e63ba6c75.png?v=20260701144004"),
            result.ImageUrl);
        Assert.Contains(result.TitleEntries, t => t.Name == "BEGINNER" && t.Have && t.ColClass == "col0");
        Assert.Contains(result.TitleEntries, t => t.Name == "EXC FOLLOWER" && !t.Have && t.ColClass == "col1");
    }

    [Fact]
    [Trait("Verifies", "POPULAR-002")]
    public async Task GetChartPopularityReportsRawTilesSeparatelyFromParsedEntries()
    {
        var html = await File.ReadAllTextAsync(
            Path.Combine(FixtureRoot, "GetChartPopularity_MixedParseability.html"));
        var api = BuildApi(html);

        var result = await api.GetChartPopularityLeaderboard(MixEnum.Phoenix2, 0,
            DateTimeOffset.UtcNow, CancellationToken.None, HttpClientReturning(html));

        Assert.Equal(3, result.RawRowCount);
        var entry = Assert.Single(result.Entries);
        Assert.Equal("District 1", (string)entry.SongName);
        Assert.Equal(ChartType.Double, entry.ChartType);
        Assert.Equal(26, (int)entry.ChartLevel);
        Assert.Equal(4, entry.Place);
        Assert.Equal("https://phoenix.piugame.com/data/song_img/district1.png?v=1", entry.SongImage);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-017")]
    public async Task ATransientConnectionFailureIsRetriedRatherThanFailingTheFetch()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetSongLeaderboard_HappyPath.html"));
        var api = BuildApi(html);
        var (client, attempts) = FlakyHttpClientReturning(html, failures: 3,
            () => new HttpRequestException("The SSL connection could not be established"));

        var result = await api.GetSongLeaderboard(MixEnum.Phoenix2, songId: "any", page: 1, CancellationToken.None,
            client);

        Assert.Equal(4, attempts.Count);
        Assert.Equal(2, result.Results.Length);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-017")]
    public async Task AConnectionThatNeverRecoversGivesUpAfterFourAttempts()
    {
        var api = BuildApi("<html></html>");
        var (client, attempts) = FlakyHttpClientReturning("<html></html>", failures: int.MaxValue,
            () => new HttpRequestException("The SSL connection could not be established"));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            api.GetSongLeaderboard(MixEnum.Phoenix2, songId: "any", page: 1, CancellationToken.None, client));

        Assert.Equal(4, attempts.Count);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-017")]
    public async Task ACancelledSweepIsNotRetried()
    {
        var api = BuildApi("<html></html>");
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var (client, attempts) = FlakyHttpClientReturning("<html></html>", failures: int.MaxValue,
            () => new OperationCanceledException(cancelled.Token));

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            api.GetSongLeaderboard(MixEnum.Phoenix2, songId: "any", page: 1, cancelled.Token, client));

        Assert.Single(attempts);
    }

    [Fact]
    public async Task ARequestTimeoutIsRetriedEvenThoughItArrivesAsACancellation()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetSongLeaderboard_HappyPath.html"));
        var api = BuildApi(html);
        var (client, attempts) = FlakyHttpClientReturning(html, failures: 2,
            () => new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout",
                new TimeoutException()));

        var result = await api.GetSongLeaderboard(MixEnum.Phoenix2, songId: "any", page: 1, CancellationToken.None,
            client);

        Assert.Equal(3, attempts.Count);
        Assert.Equal(2, result.Results.Length);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-017")]
    public async Task ASiteThatNeverAnswersFailsLikeOneThatCannotBeReached()
    {
        var api = BuildApi("<html></html>");
        var (client, attempts) = FlakyHttpClientReturning("<html></html>", failures: int.MaxValue,
            () => new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout",
                new TimeoutException()));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            api.GetSongLeaderboard(MixEnum.Phoenix2, songId: "any", page: 1, CancellationToken.None, client));

        Assert.Equal(4, attempts.Count);
    }

    [Fact]
    [Trait("Verifies", "CHECK-008")]
    public async Task GetPlayDataReadsPhoenixClearHeadlineAndExactPlateCounts()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetPlayData_Phoenix.html"));
        var api = BuildApi(html);

        var result = await api.GetPlayData(MixEnum.Phoenix, HttpClientReturning(html), bucket: "",
            CancellationToken.None);

        Assert.Equal(2776, result.Passes);
        Assert.Equal(3646, result.CatalogTotal);

        Assert.Empty(result.GradeCounts);
        Assert.Equal(1027, result.PlateCounts["mg"]);
        Assert.Equal(129, result.PlateCounts["pg"]);
        Assert.Equal(38, result.PlateCounts["rg"]);
        Assert.Equal(result.Passes, result.PlateCounts.Values.Sum());

        Assert.DoesNotContain("9", result.Buckets);
        Assert.Contains("10", result.Buckets);
        Assert.Contains("27over", result.Buckets);
        Assert.Contains("coop", result.Buckets);
    }

    [Fact]
    [Trait("Verifies", "CHECK-008")]
    public async Task GetPlayDataReadsPhoenixPerLevelBucket()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetPlayData_PhoenixLevel.html"));
        var api = BuildApi(html);

        var result = await api.GetPlayData(MixEnum.Phoenix, HttpClientReturning(html), bucket: "25",
            CancellationToken.None);

        Assert.Equal("25", result.Bucket);
        Assert.Equal(21, result.Passes);
        Assert.Equal(68, result.CatalogTotal);
        Assert.Equal(21, result.PlateCounts.Values.Sum());
    }

    [Fact]
    [Trait("Verifies", "CHECK-008")]
    public async Task GetPlayDataDeCumulatesPhoenix2GradeAndPlateTiles()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetPlayData_Phoenix2.html"));
        var api = BuildApi(html);

        var result = await api.GetPlayData(MixEnum.Phoenix2, HttpClientReturning(html), bucket: "",
            CancellationToken.None);

        Assert.Equal(16, result.Passes);
        Assert.Equal(4476, result.CatalogTotal);

        Assert.Equal(2, result.GradeCounts["SSS_PLUS"]);
        Assert.Equal(7, result.GradeCounts["SSS"]);
        Assert.Equal(2, result.GradeCounts["SS_PLUS"]);
        Assert.Equal(2, result.GradeCounts["SS"]);
        Assert.Equal(0, result.GradeCounts["S_PLUS"]);
        Assert.Equal(result.Passes, result.GradeCounts.Values.Sum());
        Assert.Equal(result.Passes, result.PlateCounts.Values.Sum());

        Assert.Contains("1", result.Buckets);
        Assert.Contains("9", result.Buckets);
    }

    [Fact]
    [Trait("Verifies", "CHECK-008")]
    public async Task GetPlayDataDeCumulatesCorrectlyWhenTheSiteOmitsEmptyTopBands()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetPlayData_Phoenix2Level.html"));
        var api = BuildApi(html);

        var result = await api.GetPlayData(MixEnum.Phoenix2, HttpClientReturning(html), bucket: "17",
            CancellationToken.None);

        Assert.False(result.GradeCounts.ContainsKey("SSS_PLUS"));
        Assert.Equal(3, result.GradeCounts["SSS"]);
        Assert.Equal(1, result.GradeCounts["SS_PLUS"]);
        Assert.Equal(5, result.Passes);
        Assert.Equal(308, result.CatalogTotal);
        Assert.Equal(result.Passes, result.GradeCounts.Values.Sum());
    }

    [Fact]
    public async Task GetPumbilityReadsThePhoenixClassicListAndItsTotal()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetPumbility_Phoenix.html"));
        var api = BuildApi(html);

        var result = await api.GetPumbility(MixEnum.Phoenix, HttpClientReturning(html), CancellationToken.None);

        Assert.Equal(64466, result.Total);
        var first = result.Entries.First();
        Assert.Equal("Doppelganger", first.SongName);
        Assert.Equal(ChartType.Double, first.ChartType);
        Assert.Equal(26, first.Level);
        Assert.Equal(PhoenixLetterGrade.AA, first.Grade);
        Assert.Equal(1460, first.Value);
        Assert.Null(first.Plate);
        Assert.Null(result.BadgeIndex);
        Assert.Null(result.BadgeImageUrl);
    }

    [Fact]
    public async Task GetPumbilityReadsThePhoenix2BreakdownCards()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetPumbility_Phoenix2.html"));
        var api = BuildApi(html);

        var result = await api.GetPumbility(MixEnum.Phoenix2, HttpClientReturning(html), CancellationToken.None);

        Assert.Equal(4902.05, result.Total);
        var first = result.Entries.First();
        Assert.Equal("Caprice of DJ Otada", first.SongName);
        Assert.Equal(ChartType.Single, first.ChartType);
        Assert.Equal(21, first.Level);
        Assert.Equal(PhoenixLetterGrade.SS, first.Grade);
        Assert.Equal(PhoenixPlate.MarvelousGame, first.Plate);
        Assert.Equal(354.24, first.Value);

        Assert.Contains(result.Entries, e => e.SongName == "Exceed2 Opening - SHORT CUT -");
        Assert.Contains(result.Entries, e => e.Value == 0);

        Assert.Equal(0, result.BadgeIndex);
        Assert.Equal(new Uri("https://piugame.com/l_img/pumbility/pumbility_00.png"),
            result.BadgeImageUrl);
    }

    [Fact]
    public async Task GetPlayLogNamesTheChartsBehindAPhoenix2GradeCell()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetPlayLog_Phoenix2.html"));
        var api = BuildApi(html);

        var result = await api.GetPlayLog(MixEnum.Phoenix2, HttpClientReturning(html), bucket: "17", type: "A",
            isGrade: true, page: 1, CancellationToken.None);

        Assert.Equal(5, result.Entries.Length);
        Assert.Equal(1, result.MaxPage);
        var first = result.Entries.First();
        Assert.Equal("Ugly duck Toccata", first.SongName);
        Assert.Equal(ChartType.Single, first.ChartType);
        Assert.Equal(17, first.Level);
    }

    [Fact]
    public async Task GetPlayLogReadsThePagerDepthOfALargePhoenixPlateCell()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetPlayLog_Phoenix.html"));
        var api = BuildApi(html);

        var result = await api.GetPlayLog(MixEnum.Phoenix, HttpClientReturning(html), bucket: "", type: "mg",
            isGrade: false, page: 1, CancellationToken.None);

        Assert.Equal(6, result.Entries.Length);
        Assert.Equal(172, result.MaxPage);
    }

    [Fact]
    public async Task GetPlayLogPicksTheGradeEndpointOnlyForGradeCells()
    {
        var html = await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetPlayLog_Phoenix2.html"));
        var (client, requests) = CapturingHttpClientReturning(html);
        var api = BuildApi(html);

        await api.GetPlayLog(MixEnum.Phoenix2, client, "17", "A", isGrade: true, 1, CancellationToken.None);
        await api.GetPlayLog(MixEnum.Phoenix2, client, "17", "mg", isGrade: false, 2, CancellationToken.None);

        Assert.Contains("user_play_log_detail2.php", requests[0].ToString());
        Assert.Contains("lv=17&type=A&page=1", requests[0].ToString());
        Assert.DoesNotContain("detail2", requests[1].ToString());
        Assert.Contains("page=2", requests[1].ToString());
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [Trait("Verifies", "QUICKREC-014")]
    public async Task ASignInTheSiteIsTooBrokenToAnswerCarriesTheSitesError(HttpStatusCode answer)
    {
        using var site = SiteAnswering(answer);

        var thrown = await Assert.ThrowsAsync<InvalidCredentialException>(() => SignInAt(site));

        Assert.Equal(answer, Assert.IsType<HttpRequestException>(thrown.InnerException).StatusCode);
    }

    [Fact]
    [Trait("Verifies", "QUICKREC-014")]
    public async Task ASignInTheSiteAnswersWithoutASessionIsARefusalAndNothingElse()
    {
        using var site = SiteAnswering(HttpStatusCode.OK);

        var thrown = await Assert.ThrowsAsync<InvalidCredentialException>(() => SignInAt(site));

        Assert.Null(thrown.InnerException);
    }

    [Fact]
    [Trait("Verifies", "QUICKREC-014")]
    public async Task ASignedInPageWithNoGameProfileSaysTheLoginWasTaken()
    {
        using var site = SiteAnswering(HttpStatusCode.OK, "GetAccountData_NoProfileUnderTheHeader.html");

        var thrown = await Assert.ThrowsAsync<InvalidCredentialException>(() => ReadCardsAt(site));

        Assert.IsType<NoGameAccountAssociatedException>(thrown.InnerException);
    }

    [Fact]
    [Trait("Verifies", "QUICKREC-014")]
    public async Task TheSitesLoginPageSaysNothingButARefusal()
    {
        using var site = SiteAnswering(HttpStatusCode.OK, "GetAccountData_LoginPage.html");

        var thrown = await Assert.ThrowsAsync<InvalidCredentialException>(() => ReadCardsAt(site));

        Assert.Null(thrown.InnerException);
    }

    private static Task SignInAt(HttpListener site)
    {
        return BuildApi("", ConfigurationFor(site))
            .GetSessionId(MixEnum.Phoenix2, "player", "hunter2", CancellationToken.None);
    }

    private static Task ReadCardsAt(HttpListener site)
    {
        var configuration = ConfigurationFor(site);
        var client = new OfficialSiteClient(BuildApi("", configuration), Mock.Of<IChartRepository>(),
            NullLogger<OfficialSiteClient>.Instance, Mock.Of<IMediator>(), Mock.Of<ICurrentUserAccessor>(),
            Mock.Of<IScoreReader>(), Mock.Of<IFileUploadClient>(), Mock.Of<IBus>(),
            Mock.Of<IDateTimeOffsetAccessor>(), Mock.Of<IDailyStepReader>(), Options.Create(configuration));
        return client.GetGameCards(MixEnum.Phoenix2, "sid123", CancellationToken.None);
    }

    private static PiuGameConfiguration ConfigurationFor(HttpListener site)
    {
        var address = site.Prefixes.Single().TrimEnd('/');
        return new PiuGameConfiguration
        {
            Phoenix2BaseUrl = address, AmPassUrl = address, RetryBaseDelayMilliseconds = 0
        };
    }

    private static HttpListener SiteAnswering(HttpStatusCode status, string? page = null)
    {
        var body = page == null ? Array.Empty<byte>() : File.ReadAllBytes(Path.Combine(FixtureRoot, page));
        return SiteAnswering(visit =>
        {
            visit.Response.StatusCode = (int)status;
            visit.Response.Close(body, false);
        });
    }

    private static HttpListener SiteAnswering(Action<HttpListenerContext> answer)
    {
        for (var port = 50100;; port++)
        {
            var site = new HttpListener();
            site.Prefixes.Add($"http://127.0.0.1:{port}/");
            try
            {
                site.Start();
            }
            catch (HttpListenerException)
            {
                continue;
            }

            _ = AnswerEveryVisit(site, answer);
            return site;
        }
    }

    private static async Task AnswerEveryVisit(HttpListener site, Action<HttpListenerContext> answer)
    {
        while (true) answer(await site.GetContextAsync());
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public async Task AVisitorReadsTheNoticesOnceTheHandshakeGaveThemACookie()
    {
        var page = await File.ReadAllBytesAsync(Path.Combine(FixtureRoot, "GetUpdateNotices_Phoenix2.html"));
        using var site = SiteAnswering(visit =>
        {
            var (isHandshake, isKnown) = (visit.Request.Url!.AbsolutePath == "/ssoc", visit.Request.Cookies["visitor"] != null);
            if (isHandshake) visit.Response.AppendCookie(new Cookie("visitor", "yes", "/"));
            else if (!isKnown) visit.Response.Redirect("/ssoc");
            visit.Response.Close(isKnown && !isHandshake ? page : [], false);
        });
        var api = BuildApi("", new PiuGameConfiguration { Phoenix2BaseUrl = site.Prefixes.Single().TrimEnd('/'), RetryBaseDelayMilliseconds = 0 });

        using var visitor = api.ClientForAVisitor(MixEnum.Phoenix2);

        Assert.Equal(3, (await api.GetUpdateNotices(MixEnum.Phoenix2, visitor, CancellationToken.None)).Count);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-003")]
    public async Task AHandshakeThatNeverEndsSaysWhereItStoppedButNotWhatItsAddressCarried()
    {
        using var site = SiteAnswering(visit =>
        {
            if (visit.Request.Url!.AbsolutePath != "/ssoc") visit.Response.Redirect("/ssoc?ticket=a-secret");
            visit.Response.Close();
        });
        var address = site.Prefixes.Single().TrimEnd('/');
        var api = BuildApi("", new PiuGameConfiguration { Phoenix2BaseUrl = address, RetryBaseDelayMilliseconds = 0 });
        using var visitor = api.ClientForAVisitor(MixEnum.Phoenix2);

        var failed = await Assert.ThrowsAnyAsync<HttpRequestException>(() => api.GetUpdateNotices(MixEnum.Phoenix2, visitor, CancellationToken.None));

        Assert.Contains($"{address}/ssoc", failed.Message);
        Assert.DoesNotContain("a-secret", failed.ToString());
    }

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    public async Task ABoardListGivesEachChartWithItsSongAndItsJacket()
    {
        var (client, asked) = CapturingHttpClientReturning(await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "Get20AboveSongs_Phoenix2.html")));

        var listed = await BuildApi("").Get20AboveSongs(MixEnum.Phoenix2, 2, CancellationToken.None, client, "27over");

        Assert.Equal("/leaderboard/over_ranking.php?lv=27over&search=&&page=2", asked.Single().PathAndQuery);
        Assert.Equal(("en", false), (listed.Language, listed.IsEnd));
        Assert.Equal([("Example Song - SHORT CUT -", "Single", 20, "djBQSnVaaXJ5OE82SUkyK0x2UjR1QT09"), ("1948", "Double", 29, "K3NNRmJXSFhPeXJuTGI1VGt3cHJVQT09"), ("8 6", "CoOp", 2, "MUo0bko1TDFvTVJtaWxqUndaZmRhUT09")],
            listed.Results.Select(song => (song.Name, song.Type, song.Difficulty, song.Id)));
        Assert.Equal("https://piugame.com/data/song_img2/89f593a1785d3586bea230b42bc994d4.png", listed.Results[0].Jacket);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-007")]
    public async Task ABoardListWithoutAChartIsAFailureAndSaysWhy()
    {
        var failed = await Assert.ThrowsAsync<InvalidOperationException>(() => BuildApi("<html><body></body></html>").Get20AboveSongs(MixEnum.Phoenix2, 1, CancellationToken.None));

        Assert.Contains("the sign-in may not have held", failed.Message);
    }

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    public async Task ASongsPageGivesItsNameAsItStandsThereAndTheLanguageItCameIn()
    {
        var (client, asked) = CapturingHttpClientReturning(await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetSongPage_Korean.html")));

        var page = await BuildApi("").GetSongPage(MixEnum.Phoenix2, client, "djBQ", CancellationToken.None);

        Assert.Equal("/leaderboard/over_ranking_view.php?no=djBQ", asked.Single().PathAndQuery);
        Assert.Equal(("ko", "리인카네이트 인 “A”"), (page.Language, page.SongName));
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task TheLanguageOfAnAccountIsSetWithOneWord()
    {
        var (client, asked) = CapturingHttpClientReturning("");

        await BuildApi("").SetLanguage(MixEnum.Phoenix2, client, "kr", CancellationToken.None);

        Assert.Equal("https://piugame.com/ajax/language_update.php", asked.Single().ToString());
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public async Task TheListOfNoticesIsReadWithTheirNumbers()
    {
        var (client, asked) = CapturingHttpClientReturning(await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetUpdateNotices_Phoenix2.html")));

        var notices = await BuildApi("").GetUpdateNotices(MixEnum.Phoenix2, client, CancellationToken.None);

        Assert.Equal("https://piugame.com/phoenix2_notice?sca=update", asked.Single().ToString());

        Assert.Equal([(362, "PIU PHOENIX 2 v1.04.0 update Notice"), (357, "PIU PHOENIX 2 v1.02.0 / v1.02.1 update Notice"), (318, "PIU PHOENIX v2.12.0 update Notice")], notices);
    }

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    public async Task ANoticeIsReadLineByLine()
    {
        var (client, asked) = CapturingHttpClientReturning(await File.ReadAllTextAsync(Path.Combine(FixtureRoot, "GetUpdateNotice_Phoenix2.html")));

        var lines = await BuildApi("").GetUpdateNotice(MixEnum.Phoenix2, client, 362, CancellationToken.None);

        Assert.Equal("/phoenix2_notice?sca=update&wr_id=362", asked.Single().PathAndQuery);

        Assert.Equal(
        [
            "PIU PHOENIX 2 v1.04.0 update Notice", "Writer : Example", "Date Created : 2026-12-23", "1. New Songs (2 songs)", "1) Title : Example & Friends", "Artist : Example Artist", "BPM : 129", "Step charts : S2, D24",
            "2) Title : Another Example", "Artist : Ω (Example)"
        ], lines);
    }

    private static PiuGameApi BuildApi(string responseHtml, PiuGameConfiguration? configuration = null)
    {
        return new PiuGameApi(
            HttpClientReturning(responseHtml),
            NullLogger<PiuGameApi>.Instance,
            Mock.Of<ICurrentUserAccessor>(),
            Options.Create(configuration ?? new PiuGameConfiguration { RetryBaseDelayMilliseconds = 0 }));
    }

    private static HttpClient HttpClientReturning(string html)
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(() => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(html, Encoding.UTF8, "text/html")
            });
        return new HttpClient(handler.Object);
    }

    private static (HttpClient Client, List<Uri> Attempts) FlakyHttpClientReturning(string html, int failures,
        Func<Exception> fault)
    {
        var attempts = new List<Uri>();
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Returns<HttpRequestMessage, CancellationToken>((req, _) =>
            {
                attempts.Add(req.RequestUri!);
                if (attempts.Count <= failures) throw fault();

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(html, Encoding.UTF8, "text/html")
                });
            });
        return (new HttpClient(handler.Object), attempts);
    }

    private static (HttpClient Client, List<Uri> Requests) CapturingHttpClientReturning(string html)
    {
        var requests = new List<Uri>();
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((req, _) => requests.Add(req.RequestUri!))
            .ReturnsAsync(() => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(html, Encoding.UTF8, "text/html")
            });
        return (new HttpClient(handler.Object), requests);
    }
}
