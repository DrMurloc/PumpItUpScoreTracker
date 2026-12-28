using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.SessionsPage;
using ScoreTracker.Web.Services;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class PlayWordsTests : ComponentTestBase
{
    private static readonly User Reno = new(Guid.NewGuid(), Name.From("RENO"), true, null, new Uri("https://piu.test/avatar.png"), null);

    private readonly SkylineNights _nights = new();
    private readonly List<RecordedPhoenixScore> _onPhoenix = [];
    private Dictionary<string, string> _settings = new() { [HardmodeOptIn.SettingKey] = "true" };

    public PlayWordsTests()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetUserByIdQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Reno);
        Mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _settings);
        Mediator.Setup(m => m.Send(It.IsAny<GetSessionHistoryQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _nights.History);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _nights.Charts);
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerMilestonesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mediator.Setup(m => m.Send(It.IsAny<GetScoreHighlightsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _nights.Highlights);
        Mediator.Setup(m => m.Send(It.IsAny<GetTitleRarityQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new TitleRarityRecord(new Dictionary<Name, int>(), 0));
        Mediator.Setup(m => m.Send(It.IsAny<GetScoreSessionsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _onPhoenix);
    }

    private async Task<(PlayWords Words, IReadOnlyList<SessionPlay> Plays)> ReadAsync(User? reader = null)
    {
        var answers = (await SessionsAnswers.ReadAsync(Reno.Id, null, _nights.Mix, reader ?? Reno, At(12, 1), Mediator.Object, Services.GetRequiredService<FeatureGate>()))!;
        return (new PlayWords(Services.GetRequiredService<IStringLocalizer<App>>(), answers), answers.Plays.Of(PlayKind.All));
    }

    private static Play Told(Chart chart, ScoreEventClassification what, Func<RecentSessionsPage.ScoreEventRecord, RecentSessionsPage.ScoreEventRecord>? kept = null) => new(chart.Id, what) { Kept = kept ?? (row => row) };

    private void Earned(Chart chart, HighlightFlags flags, HighlightDetail? detail = null) => _nights.Earned(chart, flags, detail);

    [Theory]
    [Trait("Verifies", "SESSION-017")]
    [InlineData(ScoreEventClassification.NewPass, null, "New Pass", Tone.Good)]
    [InlineData(ScoreEventClassification.Upscore, 958_028, "Upscore +1,972", Tone.Info)]
    [InlineData(ScoreEventClassification.Upscore, 960_000, "Upscore", Tone.Info)]
    [InlineData(ScoreEventClassification.Upscore, null, "Upscore", Tone.Info)]
    [InlineData(ScoreEventClassification.Break, null, "Break", Tone.Plain)]
    [InlineData(ScoreEventClassification.Played, 970_000, "Played", Tone.Plain)]
    public async Task ThePlaysClassificationIsItsTag(ScoreEventClassification what, int? best, string says, Tone tone)
    {
        _nights.Night(At(8, 25), Told(_nights.Chart(ChartType.Single, 20), what, row => row with { PreviousBest = best }));

        var (words, plays) = await ReadAsync();

        Assert.Equal((says, tone), words.TagOf(plays.Single()));
    }

    [Theory]
    [Trait("Verifies", "SESSION-017")]
    [InlineData(0, "The first Double 24 on Phoenix 2.")]
    [InlineData(1, "2nd D24.")]
    [InlineData(28, "29th D24.")]
    [InlineData(110, "111th D24.")]
    public async Task ANewPassSaysWhichOfItsFolderItIs(int before, string says)
    {
        if (before > 0) _nights.Night(At(8, 23), _nights.New(ChartType.Double, 24, before));
        _nights.Night(At(8, 25), _nights.New(ChartType.Double, 24));

        var (words, plays) = await ReadAsync();

        Assert.Equal(says, words.PlaceInFolderOf(plays.Single()));
    }

    [Theory]
    [Trait("Verifies", "SESSION-017")]
    [Trait("Verifies", "HISTORY-012")]
    [InlineData(ScoreEventClassification.NewPass, false, 1, "First play")]
    [InlineData(ScoreEventClassification.NewPass, true, 1, "First play here, passed on another mix before")]
    [InlineData(ScoreEventClassification.NewPass, false, 5, "On the 5th try")]
    [InlineData(ScoreEventClassification.NewPass, true, 2, "On the 2nd try")]
    [InlineData(ScoreEventClassification.Break, false, 1, "First play")]
    [InlineData(ScoreEventClassification.Break, false, 23, "23rd try")]
    public async Task APlayThatWasNeverPassedBeforeSaysWhichTryItWas(ScoreEventClassification what, bool isReclear, int number, string says)
    {
        var chart = _nights.Chart(ChartType.Double, 21);
        _nights.Night(At(8, 25), [.. Enumerable.Repeat(new Play(chart.Id, ScoreEventClassification.Break), number - 1), Told(chart, what, row => row with { IsReclear = isReclear, PlayNumber = number })]);

        var (words, plays) = await ReadAsync();

        Assert.Equal(says, words.PastOf(plays[0]));
    }

    [Theory]
    [Trait("Verifies", "SESSION-017")]
    [InlineData(ScoreEventClassification.NewPass, "On the 3rd try, first tried on 6 Aug")]
    [InlineData(ScoreEventClassification.Break, "3rd try, first tried on 6 Aug")]
    public async Task ATryBegunOnAnotherEveningSaysWhen(ScoreEventClassification what, string says)
    {
        var chart = _nights.Chart(ChartType.Double, 21);
        _nights.Night(At(8, 6), new Play(chart.Id, ScoreEventClassification.Break), new Play(chart.Id, ScoreEventClassification.Break));
        _nights.Night(At(8, 25), Told(chart, what, row => row with { PlayNumber = 3 }));

        var (words, plays) = await ReadAsync();

        Assert.Equal(says, words.PastOf(plays.Single()));
    }

    [Theory]
    [Trait("Verifies", "SESSION-017")]
    [Trait("Verifies", "HISTORY-012")]
    [InlineData(0, 1, "On the 1st try")]
    [InlineData(2, 1, "On the 3rd try, first tried on 6 Aug")]
    [InlineData(2, 6, "On the 3rd try, first tried on 6 Aug. Attempt 9")]
    public async Task AChartClearedAndThenBeatenInOneImportWasPassedOnTheFirstOfThem(int fails, int clears, string says)
    {
        var chart = _nights.Chart(ChartType.Double, 18);
        if (fails > 0) _nights.Night(At(8, 6), Enumerable.Repeat(new Play(chart.Id, ScoreEventClassification.Break), fails).ToArray());
        _nights.Night(At(8, 25), [.. Enumerable.Repeat(new Play(chart.Id, ScoreEventClassification.Played), clears), Told(chart, ScoreEventClassification.NewPass, row => row with { PlayNumber = fails + clears + 1 })]);

        var (words, plays) = await ReadAsync();

        Assert.Equal(says, words.PastOf(plays[0]));
    }

    [Theory]
    [Trait("Verifies", "SESSION-017")]
    [Trait("Verifies", "HISTORY-012")]
    [InlineData(955_000, 2, true, "Was 955,000, first passed on 23 Aug")]
    [InlineData(955_000, 2, false, "Was 955,000, first passed earlier in this session")]
    [InlineData(955_000, 8, true, "Was 955,000, first passed on 23 Aug. Attempt 8")]
    [InlineData(960_000, 2, true, "The same score with a better plate, first passed on 23 Aug")]
    [InlineData(960_000, 5, false, "The same score with a better plate, first passed earlier in this session. Attempt 5")]
    public async Task ABetterScoreSaysWhatItBeat(int best, int number, bool isFromAnotherSession, string says)
    {
        var chart = _nights.Chart(ChartType.Double, 21);
        var better = Told(chart, ScoreEventClassification.Upscore, row => row with { PreviousBest = best, PlayNumber = number });
        if (isFromAnotherSession)
        {
            _nights.Night(At(8, 23), New(chart));
            _nights.Night(At(8, 25), better);
        }
        else _nights.Night(At(8, 25), New(chart), better);

        var (words, plays) = await ReadAsync();

        Assert.Equal(says, words.PastOf(plays[0]));
    }

    [Fact]
    [Trait("Verifies", "SESSION-017")]
    public async Task APlayThatChangedNothingSaysWhatTheBestStays()
    {
        var chart = _nights.Chart(ChartType.Double, 21);
        _nights.Night(At(8, 25), New(chart) with { Kept = row => row with { Score = 985_041 } }, new Play(chart.Id, ScoreEventClassification.Break), Told(chart, ScoreEventClassification.Played, row => row with { PreviousBest = 985_041, PlayNumber = 6 }));

        var (words, plays) = await ReadAsync();

        Assert.Equal(["The best stays 985,041. Attempt 6", "The best stays 985,041", "First play"], plays.Select(words.PastOf));
    }

    [Fact]
    [Trait("Verifies", "SESSION-017")]
    public async Task APlayThatBeatTheBestAndWasBeatenInTheSameImportSaysWhatItBeat()
    {
        var chart = _nights.Chart(ChartType.Double, 18);
        _nights.Night(At(8, 6), New(chart).Scoring(994_292));
        _nights.Night(At(8, 25), Told(chart, ScoreEventClassification.Played).Scoring(998_700, 994_292), new Play(chart.Id, ScoreEventClassification.Break).Scoring(999_100, 994_292), Better(chart).Scoring(999_400, 994_292));

        var (words, plays) = await ReadAsync();

        Assert.Equal(["Was 994,292, first passed on 6 Aug", "The best stays 998,700", "Was 994,292"], plays.Select(words.PastOf));
    }

    [Fact]
    [Trait("Verifies", "SESSION-014")]
    public async Task APlayWearsItsMarksInTheirOrderWithTheirTips()
    {
        var chart = _nights.Chart(ChartType.Double, 21);
        _onPhoenix.Add(new RecordedPhoenixScore(chart.Id, 955_000, null, false, At(1, 1)));
        _nights.Night(At(8, 25), Told(chart, ScoreEventClassification.NewPass, row => row with { IsReclear = true }));
        Earned(chart, HighlightFlags.PumbilityTop50 | HighlightFlags.HardmodeTop50 | HighlightFlags.FolderCompletion90 | HighlightFlags.FolderDebut | HighlightFlags.OfficialBoardPlacement,
            new HighlightDetail(PumbilityRank: 8, PumbilityGain: 5.96, HardmodeRank: 3, HardmodeGain: 339.4, OfficialPlace: 1_196, CompetitiveBaseline: 20.1, AttemptsBeforeClear: 2, FolderDebutOrdinal: 1));

        var (words, plays) = await ReadAsync();

        Assert.Equal(
        [
            (PlayMarkKind.Top50, "#8", "In your PUMBILITY top 50"), (PlayMarkKind.Gain, "+5.9", "What this play added to your PUMBILITY"),
            (PlayMarkKind.Hardmode, "#3", "In your Hardmode fifty"), (PlayMarkKind.HardmodeGain, "+339", "What this play added to your Hardmode pool"),
            (PlayMarkKind.Folder, null, "Nearly complete folder"), (PlayMarkKind.Rates, "20.7", "What this score rates, against your level when the session reached it"),
            (PlayMarkKind.Official, "~#1,196", "Estimated place on the official board"), (PlayMarkKind.Elsewhere, "other mix", "Passed in other mixes"),
            (PlayMarkKind.OverPhoenix, "+5,000 over Phoenix", "The first Phoenix 2 score to beat your Phoenix 1 best")
        ], words.MarksOf(plays.Single()).Select(mark => (mark.Kind, mark.Number, mark.Words)));
    }

    [Fact]
    [Trait("Verifies", "SESSION-014")]
    public async Task SomebodyElsesMarksNameThemAndNeverSayYou()
    {
        var chart = _nights.Chart(ChartType.Double, 21);
        _onPhoenix.Add(new RecordedPhoenixScore(chart.Id, 955_000, null, false, At(1, 1)));
        _nights.Night(At(8, 25), New(chart));
        Earned(chart, HighlightFlags.PumbilityTop50 | HighlightFlags.HardmodeTop50, new HighlightDetail(PumbilityGain: 5.96, HardmodeGain: 339.4, CompetitiveBaseline: 20.1));

        var (words, plays) = await ReadAsync(new User(Guid.NewGuid(), Name.From("Visitor"), true, null, new Uri("https://piu.test/avatar.png"), null));

        Assert.Equal(
        [
            "In RENO’s PUMBILITY top 50", "What this play added to RENO’s PUMBILITY", "In RENO’s Hardmode fifty", "What this play added to RENO’s Hardmode pool",
            "What this score rates, against RENO’s level when the session reached it", "The first Phoenix 2 score to beat RENO’s Phoenix best"
        ], words.MarksOf(plays.Single()).Select(mark => mark.Words));
    }

    [Theory]
    [Trait("Verifies", "SESSION-020")]
    [Trait("Verifies", "HARDMODE-015")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WithTheOwnersHardmodeOffItsMarksAreGoneAndItMakesNoHighlight(bool isOn)
    {
        if (!isOn) _settings = [];
        var chart = _nights.Chart(ChartType.Double, 21);
        _nights.Night(At(8, 25), New(chart));
        Earned(chart, HighlightFlags.HardmodeTop50, new HighlightDetail(HardmodeRank: 3, HardmodeGain: 339));

        var (words, plays) = await ReadAsync();

        Assert.Equal(isOn, plays.Single().IsHighlight);
        Assert.Equal(isOn ? 2 : 0, words.MarksOf(plays.Single()).Count);
    }

    [Fact]
    [Trait("Verifies", "SESSION-015")]
    public async Task APhoenixSessionAsksForNoPhoenixBest()
    {
        var phoenix = new SkylineNights(MixEnum.Phoenix);
        Mediator.Setup(m => m.Send(It.IsAny<GetSessionHistoryQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(phoenix.History);
        phoenix.Night(At(8, 25), phoenix.New(ChartType.Single, 20));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(phoenix.Charts);

        await SessionsAnswers.ReadAsync(Reno.Id, null, MixEnum.Phoenix, Reno, At(12, 1), Mediator.Object, Services.GetRequiredService<FeatureGate>());

        Mediator.Verify(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "HISTORY-009")]
    [InlineData(ChartType.Double, false, false, null, 47, false)]
    [InlineData(ChartType.Single, true, false, null, 47, true)]
    [InlineData(ChartType.Double, true, false, null, 47, false)]
    [InlineData(ChartType.Double, true, false, "Superb Game", 47, false)]
    [InlineData(ChartType.Double, false, true, null, 42, false)]
    public async Task AStageBreakSaysHowFarInItWasAndWhatEndedIt(ChartType type, bool isACommand, bool isAWalkOff, string? plate, int percentIn, bool isMaybeTheOtherPad)
    {
        var chart = _nights.Chart(type, 21);
        _nights.Night(At(8, 25), Told(chart, ScoreEventClassification.Break, row => row with { Score = null, Plate = null, IsStageBroken = true, JudgedNotes = 425, IsNonLifebarBreak = isACommand, IsWalkOff = isAWalkOff, PassPlate = plate }));

        var (_, plays) = await ReadAsync();
        var end = PlayWords.ScoreOf(plays.Single()).End!;

        Assert.Equal((percentIn, isMaybeTheOtherPad || type == ChartType.Single), (end.PercentIn, end.MaybeTheOtherPad));
        Assert.Equal(new StageBreakCause(isACommand, plate == null ? null : PhoenixPlate.SuperbGame, null, isAWalkOff), end.Cause);
    }

    [Theory]
    [Trait("Verifies", "SESSION-017")]
    [InlineData(960_000, false, PhoenixPlate.SuperbGame)]
    [InlineData(960_000, true, null)]
    [InlineData(null, false, null)]
    [InlineData(null, true, null)]
    public async Task AFinishedPlayShowsItsScoreAndABrokenOneNoPlate(int? score, bool isBroken, PhoenixPlate? plate)
    {
        _nights.Night(At(8, 25), Told(_nights.Chart(ChartType.Double, 21), ScoreEventClassification.Played, row => row with { Score = score, IsBroken = isBroken }));

        var (_, plays) = await ReadAsync();
        var entry = PlayWords.ScoreOf(plays.Single());

        Assert.Equal((score, isBroken, plate, null), (entry.Number, entry.Result.IsBroken, entry.Result.Plate, entry.End));
        Assert.Equal(score != null && !isBroken, plays.Single().Measured != null);
    }
}
