using System.Globalization;
using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class TimeTests : ComponentTestBase
{
    private static readonly DateTimeOffset AlreadyTomorrowInSeoul = new(2026, 10, 20, 23, 30, 0, TimeSpan.Zero);

    [Theory]
    [Trait("Verifies", "LIB-009")]
    [InlineData("en-US", "20 Oct 2026 UTC")]
    [InlineData("en-ZW", "20 Oct 2026 UTC")]
    [InlineData("es-ES", "20 oct 2026 UTC")]
    [InlineData("es-MX", "20 oct 2026 UTC")]
    [InlineData("fr-FR", "20 oct. 2026 UTC")]
    [InlineData("it-IT", "20 ott 2026 UTC")]
    [InlineData("ja-JP", "2026年10月20日 UTC")]
    [InlineData("ko-KR", "2026년 10월 20일 UTC")]
    [InlineData("pt-BR", "20 de out. de 2026 UTC")]
    [InlineData("", "20 Oct 2026 UTC")]
    public void WhereTheReaderIsNobodyKnowsYetSoTheFirstAnswerSaysWhoseDayItIs(string language, string said)
    {
        Assert.Equal(said, In(language, () => Draw(AlreadyTomorrowInSeoul).TextContent));
    }

    [Theory]
    [Trait("Verifies", "LIB-009")]
    [InlineData(0, "2026-10-01")]
    [InlineData(-5, "2026-10-01")]
    [InlineData(9, "2026-10-01")]
    public void ADayIsTheSameEverywhereAndHasNoZone(int hoursFromUtc, string day)
    {
        var time = Draw(new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.FromHours(hoursFromUtc)), TimeStyle.Day);

        Assert.Equal((day, "1 Oct 2026"), (time.GetAttribute("datetime"), time.TextContent));
    }

    [Theory]
    [InlineData(TimeStyle.Ago, "ago", "just now")]
    [InlineData(TimeStyle.Date, "date", null)]
    [InlineData(TimeStyle.Day, "day", null)]
    [InlineData(TimeStyle.DateTime, "date-time", null)]
    [InlineData(TimeStyle.Clock, "clock", null)]
    [InlineData(TimeStyle.Left, "left", "{0}\u00a0left")]
    [InlineData(TimeStyle.InWeek, "in-week", "now|{0} min ago|{0} h ago|Weekly Charts: today|Weekly Charts: yesterday")]
    public void TheScriptIsToldTheStyleAndTheWordsItCannotKnow(TimeStyle style, string name, string? words)
    {
        var time = Draw(AlreadyTomorrowInSeoul, style);

        Assert.Equal((name, words), (time.GetAttribute("data-as"), time.GetAttribute("data-words")));
    }

    [Theory]
    [Trait("Verifies", "LIB-009")]
    [InlineData("en-US", "Monday")]
    [InlineData("en-ZW", "Monday")]
    [InlineData("es-MX", "lunes")]
    [InlineData("fr-FR", "lundi")]
    [InlineData("it-IT", "lunedì")]
    [InlineData("ja-JP", "月曜日")]
    [InlineData("ko-KR", "월요일")]
    [InlineData("pt-BR", "segunda")]
    public void InsideAWeekTheFirstAnswerIsTheBoardsDayAsPeopleSayIt(string language, string day)
    {
        var stillMondayOnTheBoards = new DateTimeOffset(2026, 11, 24, 4, 59, 0, TimeSpan.Zero);

        Assert.Equal(day, In(language, () => Draw(stillMondayOnTheBoards, TimeStyle.InWeek).TextContent));
        Assert.NotEqual(day, In(language, () => Draw(stillMondayOnTheBoards.AddMinutes(1), TimeStyle.InWeek).TextContent));
        Assert.Equal(day, In(language, () => BoardDay.NameOf(stillMondayOnTheBoards)));
    }

    [Fact]
    public void ItsMomentIsWrittenInUtcWhateverZoneThePageHandsOver()
    {
        var inSeoul = AlreadyTomorrowInSeoul.ToOffset(TimeSpan.FromHours(9));

        Assert.Equal(("2026-10-20T23:30:00Z", "20 Oct 2026 UTC"), (Draw(inSeoul).GetAttribute("datetime"), Draw(inSeoul).TextContent));
    }

    [Fact]
    public void ARangeHasBothEndsAndWordsStandAroundIt()
    {
        var time = RenderComponent<Time>(p => p.Add(t => t.At, AlreadyTomorrowInSeoul).Add(t => t.Until, AlreadyTomorrowInSeoul.AddDays(6))
            .Add(t => t.As, TimeStyle.Date).Add(t => t.Prefix, "Open {0}").Add(t => t.Ends, "Closed")).Find("time");

        Assert.Equal("Open 20 Oct 2026 – 26 Oct 2026 UTC", time.TextContent);
        Assert.Equal(("2026-10-26T23:30:00Z", "Open {0}", "Closed"), (time.GetAttribute("data-until"), time.GetAttribute("data-prefix"), time.GetAttribute("data-ends")));
    }

    [Fact]
    public void NoMachineTranslatesIt()
    {
        Assert.Equal("no", Draw(AlreadyTomorrowInSeoul).GetAttribute("translate"));
    }

    private AngleSharp.Dom.IElement Draw(DateTimeOffset at, TimeStyle style = TimeStyle.Ago) =>
        RenderComponent<Time>(p => p.Add(t => t.At, at).Add(t => t.As, style)).Find("time.piu-time");

    private static T In<T>(string language, Func<T> read)
    {
        var was = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        try
        {
            return read();
        }
        finally
        {
            CultureInfo.CurrentUICulture = was;
        }
    }
}
