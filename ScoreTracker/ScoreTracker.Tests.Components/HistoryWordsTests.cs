using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.SessionsPage;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class HistoryWordsTests : ComponentTestBase
{
    private readonly SkylineNights _nights = new();

    private HistoryWords Words(SkylineNights? nights = null) => new(Services.GetRequiredService<IStringLocalizer<App>>(), (nights ?? _nights).Skyline);

    private SkylineSession Latest => _nights.Skyline.Latest!;

    private Play After(int minutes) => New(_nights.Chart(ChartType.Single, 16)) with { After = minutes };

    [Theory]
    [Trait("Verifies", "SESSION-017")]
    [InlineData("3:44 pm.", 0)]
    [InlineData("3:44 pm to 11:23 pm, 7 h 39 min.", 0, 230, 459)]
    [InlineData("3:44 pm to 4:12 pm, 28 min.", 0, 28)]
    [InlineData("3:44 pm to 5:44 pm, 2 h.", 0, 120)]
    [InlineData("Wed 25 Nov, 3:44 pm to 4:44 pm, 2 plays. Thu 26 Nov, 3:44 pm, 1 play.", 0, 60, 1440)]
    [InlineData("4 evenings, Wed 25 Nov to Sat 28 Nov.", 0, 1440, 2880, 4320)]
    public void TheLineOverThePlaysBeginsWithWhenTheyWerePlayed(string says, params int[] minutes)
    {
        _nights.Night(At(11, 25, 15, 44), minutes.Select(After).ToArray());

        Assert.Equal($"{says} Official import, Phoenix 2", Words().WhenAndWhere(Latest));
    }

    [Theory]
    [Trait("Verifies", "SESSION-033")]
    [InlineData("officialImport", "SIXMAIN", "Official import from the card SIXMAIN, Phoenix 2", "Phoenix 2 import. S16")]
    [InlineData("officialImport", null, "Official import, Phoenix 2", "Phoenix 2 import. S16")]
    [InlineData("csv", null, "CSV upload, Phoenix 2", "Phoenix 2, CSV upload. S16")]
    [InlineData("backfill", null, "Backfill, Phoenix 2", "Phoenix 2, backfill. S16")]
    [InlineData("api:some-tool", null, "Play session, Phoenix 2", "Phoenix 2, play session. S16")]
    [InlineData("manual", null, "Play session, Phoenix 2", "Phoenix 2, play session. S16")]
    public void ASourceHasOneNameOverThePlaysAndOnTheCard(string source, string? card, string overThePlays, string onTheCard)
    {
        _nights.Night(At(11, 25, 15, 44), After(0));
        _nights.LastCameFrom(source, card);

        Assert.Equal($"3:44 pm. {overThePlays}", Words().WhenAndWhere(Latest));
        Assert.Equal(onTheCard, Words().OriginOf(Latest));
    }

    [Fact]
    [Trait("Verifies", "SESSION-022")]
    public void ACardSaysWhichSessionItIsWhenItWasAndWhatItHeld()
    {
        _nights.Night(At(11, 25, 15, 44), [.. _nights.New(ChartType.Single, 21), .. _nights.New(ChartType.Single, 16, 1_039), .. _nights.New(ChartType.Double, 20), .. _nights.New(ChartType.CoOp, 2), .. _nights.New(ChartType.CoOp, 4)]);
        _nights.Night(At(11, 26, 9), Better(_nights.Charts[0]) with { After = 5 }, New(_nights.Chart(ChartType.Single, 16)) with { After = 5 * 24 * 60 });
        var (first, second) = (_nights.Skyline.Sessions[0], Latest);

        Assert.Equal(("Session 1", "1,043 new", "0 better", "1,043 plays"), (Words().TitleOf(first), Words().NewOf(first), Words().BetterOf(first), Words().PlaysOf(first)));
        Assert.Equal("Phoenix 2 import. S16–21, D20, Co-op ×2–4", Words().OriginOf(first));
        Assert.Equal(("Session 2", "26 Nov to 1 Dec", "1 new (one)", "1 better (one)", "2 plays"), (Words().TitleOf(second), Words().WhenOf(second), Words().NewOf(second), Words().BetterOf(second), Words().PlaysOf(second)));
    }

    [Fact]
    [Trait("Verifies", "SESSION-022")]
    public void ACardSaysWhenItsEveningBegan()
    {
        _nights.Night(At(11, 25, 15, 44), After(0), After(230), After(459));

        Assert.Equal("Wed 25 Nov, 3:44 pm", Words().WhenOf(Latest));
    }

    [Fact]
    [Trait("Verifies", "SESSION-022")]
    public void OnRiseTheDoublesOfACardAreHalfDoubles()
    {
        var rise = new SkylineNights(MixEnum.Rise);
        rise.Night(At(11, 25), [.. rise.New(ChartType.HalfDouble, 18), .. rise.New(ChartType.HalfDouble, 20)]);

        Assert.Equal("Rise import. HD18–20", Words(rise).OriginOf(rise.Skyline.Latest!));
    }

    [Fact]
    [Trait("Verifies", "GHOST-003")]
    [Trait("Verifies", "SESSION-022")]
    public void ABorrowedHalfDoubleKeepsItsOwnLetters()
    {
        _nights.Night(At(8, 23), [.. _nights.New(ChartType.Double, 18), New(_nights.Ghost(ChartType.HalfDouble, 21)), New(_nights.Ghost(ChartType.HalfDouble, 23))]);

        Assert.EndsWith(" D18, HD21–23", Words().OriginOf(Latest), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "SESSION-031")]
    public void ThePlaysFromBeforeSessionsWereKeptHaveACardWithoutANumber()
    {
        _nights.BeforeSessions(At(7, 17), After(0), After(3 * 24 * 60));

        Assert.Equal(("Before sessions", "17 to 20 Jul", "Phoenix 2. Recorded before session capture. S16"), (Words().TitleOf(Latest), Words().WhenOf(Latest), Words().OriginOf(Latest)));
    }

    [Theory]
    [Trait("Verifies", "SESSION-030")]
    [InlineData(1, "The count starts here")]
    [InlineData(2, "Both sessions together")]
    [InlineData(3, "All 3 sessions together")]
    public void TheSumsSayHowManySessionsTheyAreOf(int sessions, string title)
    {
        foreach (var day in Enumerable.Range(1, sessions)) _nights.Night(At(8, day), After(0));

        Assert.Equal(title, Words().TogetherOf(Latest));
    }

    [Theory]
    [Trait("Verifies", "SESSION-030")]
    [Trait("Verifies", "SESSION-031")]
    [InlineData(0, "Phoenix 2, since 23 August")]
    [InlineData(1, "Phoenix 2, since 23 August. With 1 play from before sessions were kept")]
    [InlineData(1_015, "Phoenix 2, since 23 August. With 1,015 plays from before sessions were kept")]
    public void TheSumsSaySinceWhichDayAndHowManyPlaysHadNoSession(int older, string says)
    {
        _nights.PlaysCountSince = At(8, 23);
        if (older > 0) _nights.BeforeSessions(At(8, 23), _nights.New(ChartType.Single, 15, older));
        _nights.Night(At(8, 25), After(0));

        Assert.Equal(says, Words().SinceWhen(Latest));
    }

    [Fact]
    [Trait("Verifies", "SESSION-030")]
    public void ASessionFromBeforeTheFirstPlayThatCountsSaysNoDay()
    {
        _nights.Night(At(6, 20), After(0));
        Assert.Equal("Phoenix 2", Words().SinceWhen(Latest));

        _nights.PlaysCountSince = At(8, 23);
        Assert.Equal("Phoenix 2", Words().SinceWhen(Latest));
    }

    [Theory]
    [Trait("Verifies", "SESSION-030")]
    [InlineData("49,649", "past 1,250,000 in the sums", 1_244_015, 49_649)]
    [InlineData("50,000", "the most of any session", 10, 20, 30, 40, 50_000)]
    [InlineData("50", "the 2nd most", 10, 20, 30, 60, 50)]
    [InlineData("5", null, 10, 20, 30, 60, 5)]
    public void ASumSaysWhatIsSpecialAboutTheSession(string added, string? says, params int[] arrows)
    {
        foreach (var many in arrows) _nights.Night(At(8, 1), Sums(arrows: many), After(0));

        var sum = SumSoFar.UpTo(Latest, _nights.Skyline).First();

        Assert.Equal((added, says), (Words().Written(sum, sum.Added), Words().NewsOf(sum)));
    }

    [Fact]
    [Trait("Verifies", "SESSION-030")]
    public void TimeIsSaidInHoursAndMinutes()
    {
        _nights.Night(At(8, 1), Sums(hours: 47.98), After(0));
        _nights.Night(At(8, 2), Sums(hours: 2.02), After(0));

        var time = SumSoFar.UpTo(Latest, _nights.Skyline).First(sum => sum.Kind == SumKind.Time);

        Assert.Equal(("50 h", "2 h 1 min", "past 50 h"), (Words().Written(time, time.Total), Words().Written(time, time.Added), Words().NewsOf(time)));
    }

    [Theory]
    [Trait("Verifies", "SESSION-022")]
    [InlineData("fr-FR", "mer. 25 nov., 15:44")]
    [InlineData("ja-JP", "11月25日(水), 15:44")]
    [InlineData("ko-KR", "11월 25일 (수), 오후 3:44")]
    public void DaysAndTimesAreWrittenAsTheLanguageWritesThem(string language, string when)
    {
        _nights.Night(At(11, 25, 15, 44), After(0));
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(language);
        try
        {
            Assert.Equal(when, Words().WhenOf(Latest).Replace('\u202f', ' '));
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }
}
