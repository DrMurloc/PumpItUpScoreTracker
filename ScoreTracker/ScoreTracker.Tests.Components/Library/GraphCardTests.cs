using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class GraphCardTests : ComponentTestBase
{
    private static readonly Axis Weeks = new() { Days = [new(2026, 10, 7), new(2026, 10, 14), new(2026, 10, 21)], Name = "Week" };
    private static readonly Axis Worth = new(17_600, 17_800) { Write = Written.Cents };

    public GraphCardTests()
    {
        this.RenderStatic();
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void ItSaysItsAnswerInASentenceAndHasTheSameNumbersAsATableTheNewestFirst()
    {
        var card = Card(new GraphLine("PUMBILITY", [17558.06, null, 17737.55]));

        Assert.Equal(("PUMBILITY", "Up 397 since 29 July."), (card.Find("h3 > span").FirstChild!.TextContent.Trim(), card.Find(".answer").TextContent));
        Assert.Equal(["Week", "PUMBILITY"], card.FindAll(".numbers thead th").Select(head => head.TextContent));
        Assert.Equal(["21 Oct 17,737.55", "14 Oct –", "7 Oct 17,558.06"], card.FindAll(".numbers tbody tr").Select(row => string.Join(' ', row.Children.Select(cell => cell.TextContent))));
        Assert.Equal("17,737<i>.55</i>", card.Find(".numbers tbody td").InnerHtml);
        Assert.Equal(["Show the numbers", "Show the graph"], card.FindAll("[data-turn]").Select(button => button.TextContent).OrderDescending());
        Assert.All(card.FindAll("[data-turn]"), button => Assert.True(button.HasAttribute("data-local")));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void WhereTheNumberAboveItAlreadySaidItThereIsNoAnswerButStillTheNumbers()
    {
        var card = RenderComponent<GraphCard>(p => p.Add(c => c.Title, "Since July").AddChildContent<LineGraph>(g => Fill(g, new GraphLine("PUMBILITY", [17558.06, 17654.37, 17737.55]))));

        Assert.Empty(card.FindAll(".answer"));
        Assert.True(card.Find(".piu-graphcard").HasAttribute("data-bare"));
        Assert.Equal(3, card.FindAll(".numbers tbody tr").Count);
        Assert.Equal("Show the numbers", card.Find(".piu-help").TextContent.Trim());
    }

    [Theory]
    [InlineData("Needs 10 passes, you have 4.", "Needs 10 passes, you have 4.")]
    [InlineData(null, "Nothing here yet.")]
    [Trait("Verifies", "LIB-024")]
    public void WithTooFewNumbersItSaysWhatIsMissingInPlaceOfADrawing(string? tooFew, string says)
    {
        var card = RenderComponent<GraphCard>(p => p.Add(c => c.Title, "Singles level").Add(c => c.TooFew, tooFew).AddChildContent<LineGraph>(g => Fill(g, new GraphLine("PUMBILITY", [null, null, null]))));

        Assert.Equal(says, card.Find(".body").TextContent.Trim());
        Assert.Empty(card.FindAll(".piu-graph, .numbers, .read, [data-turn], .keys"));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void AGraphInsideAPartOfItsOwnIsHeardAsWell()
    {
        var card = RenderComponent<GraphCard>(p => p.Add(c => c.Title, "Singles level").AddChildContent<ScoreTracker.Storybook.Examples.GraphCard.Singles>());

        Assert.Equal(["Week", "Phoenix 2", "Phoenix"], card.FindAll(".numbers thead th").Select(head => head.TextContent));
        Assert.Equal("13", card.Find("[role=slider]").GetAttribute("aria-valuemax"));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void NewNumbersReachTheTableTheKeyAndWhatIsRead()
    {
        var card = Card(new GraphLine("PUMBILITY", [17558.06, 17654.37, 17737.55]));
        var read = card.Find(".read").TextContent;

        card.SetParametersAndRender(p => p.AddChildContent<LineGraph>(g => Fill(g, new GraphLine("You", [17558.06, 17654.37, 17740]), new GraphLine("TWISTR", [17600, 17610, 17620], LineLook.Dashed))));

        Assert.Equal(("21 Oct17,737.55", "21 OctYou 17,740.00TWISTR 17,620.00"), (read, card.Find(".read").TextContent));
        Assert.Equal(["Week", "You", "TWISTR"], card.FindAll(".numbers thead th").Select(head => head.TextContent));
        Assert.Equal(["You", "TWISTR"], card.FindAll(".keys > *").Select(key => key.TextContent));
        Assert.Equal("21 Oct, You 17,740.00, TWISTR 17,620.00", card.Find("[role=slider]").GetAttribute("aria-valuetext"));
    }

    [Fact]
    public void AGraphThatGoesTakesItsNumbersAlongAndAnotherBringsItsOwn()
    {
        var card = Card(new GraphLine("PUMBILITY", [17558.06, 17654.37, 17737.55]));

        card.SetParametersAndRender(p => p.AddChildContent<BarGraph>(g => g.Add(b => b.Label, "By level").Add(b => b.BarHead, "Level").Add(b => b.YAxis, new() { Name = "Charts" }).Add(b => b.Bars, [new("20", 9), new("21", 21)])));
        Assert.Equal(["Level", "Charts"], card.FindAll(".numbers thead th").Select(head => head.TextContent));

        card.SetParametersAndRender(p => p.AddChildContent("<p>Nothing drawn</p>"));
        Assert.Empty(card.FindAll(".numbers, .read, .keys"));
    }

    [Fact]
    public void OfTwoGraphsInOneCardItSaysTheNumbersOfTheFirst()
    {
        var card = RenderComponent<GraphCard>(p => p.Add(c => c.Title, "PUMBILITY").AddChildContent<LineGraph>(g => Fill(g, new GraphLine("You", [1, 2, 3]))).AddChildContent<LineGraph>(g => Fill(g, new GraphLine("TWISTR", [4, 5, 6]))));

        Assert.Equal(["Week", "You"], card.FindAll(".numbers thead th").Select(head => head.TextContent));
        Assert.Equal(2, card.FindAll(".piu-graph").Count);
    }

    [Fact]
    public void TheKeyComesWithTheSecondLineAndDrawsWhatTheGraphDraws()
    {
        Assert.Empty(Card(new GraphLine("PUMBILITY", [1, 2, 3])).FindAll(".keys"));

        var card = Card(new GraphLine("Phoenix 2", [1, 2, 3], Color: "chart-singles"), new GraphLine("Phoenix", [1, 1, 1], LineLook.Dashed, "mix-ink-muted"), new GraphLine("Middle half", [1, 2, 1, 2, 1, 2], LineLook.Band));

        Assert.Equal("Key\u2060", card.Find(".keys").GetAttribute("aria-label"));
        Assert.Equal([("Phoenix 2", "1", null, "--c:var(--chart-singles)"), ("Phoenix", "2", "1", "--c:var(--mix-ink-muted)"), ("Middle half", "3", null, "--c:var(--mix-primary)")],
            card.FindAll(".keys > span").Select(key => (key.TextContent, key.GetAttribute("data-s"), key.QuerySelector(".mark")!.GetAttribute("data-dash"), key.QuerySelector(".mark")!.GetAttribute("style"))));
        Assert.Equal(["line", "line", "band"], card.FindAll(".keys .mark").Select(mark => mark.GetAttribute("data-look")));
    }

    [Fact]
    public void AKeyThatSaysWhetherItIsOnIsPressedAndYouHaveNoLineToTakeAway()
    {
        var card = RenderComponent<GraphCard>(p => p.Add(c => c.Title, "Scores").Add(c => c.Keys, [new(Mark.Line, "Middle") { On = true }, new(Mark.Dashed, "On Phoenix") { On = false }, new(Mark.You, "You")])
            .AddChildContent<LineGraph>(g => Fill(g, new GraphLine("Middle", [1, 2, 3]), new GraphLine("On Phoenix", [1, 1, 1], LineLook.Dashed))));

        Assert.Equal([("Middle", "true", "1"), ("On Phoenix", "false", "2")], card.FindAll(".keys > button[data-local]").Select(key => (key.TextContent, key.GetAttribute("aria-pressed"), key.GetAttribute("data-s"))));
        Assert.Equal(("You", null), (card.Find(".keys > span").TextContent, card.Find(".keys > span").GetAttribute("data-s")));
        Assert.Equal("2", card.Find(".piu-graphcard").GetAttribute("data-off"));
    }

    [Theory]
    [InlineData(typeof(LineGraph), "line")]
    [InlineData(typeof(BarGraph), "bar")]
    [Trait("Verifies", "LIB-004")]
    [Trait("Verifies", "LIB-010")]
    public void OnItsWayItKeepsItsHeightInTheShapeOfItsGraphAndNumbersThatAreNotThereYetAreNoFault(Type graph, string shape)
    {
        var card = RenderComponent<GraphCard>(p => p.Add(c => c.Title, "Luzia’s week").Add(c => c.Load, Load.First).Add(c => c.Answer, "49 of 64 charts on Saturday.").AddChildContent(builder =>
        {
            builder.OpenComponent(0, graph);
            builder.AddComponentParameter(1, "Label", "Not there yet");
            foreach (var (missing, at) in (graph == typeof(LineGraph) ? new[] { "Series", "XAxis", "YAxis" } : ["Bars", "YAxis"]).Select((name, at) => (name, at))) builder.AddComponentParameter(at + 2, missing, null);
            builder.CloseComponent();
        }));

        Assert.Equal(shape, card.Find(".body > .wait").GetAttribute("data-kind"));
        Assert.Equal(("true", "first"), (card.Find(".piu-graphcard").GetAttribute("aria-busy"), card.Find(".piu-graphcard").GetAttribute("data-load")));
        Assert.DoesNotContain("49 of 64", card.Markup);
        Assert.Empty(card.FindAll(".few, .numbers, [data-turn]"));
    }

    [Fact]
    public void OneOfTheSitesOwnExplanationsKeepsItsPictureAndItsLinkBesideTheWayToTheNumbers()
    {
        var card = RenderComponent<GraphCard>(p => p.Add(c => c.Title, "PUMBILITY").Add(c => c.Help, HelpText.Pumbility).AddChildContent<LineGraph>(g => Fill(g, new GraphLine("PUMBILITY", [1, 2, 3]))));
        var box = card.Find(".piu-help > .pad");

        Assert.StartsWith("The sum of your 50", box.TextContent.Trim());
        Assert.Equal(("How it works", "Show the numbers"), (box.QuerySelector("a")!.TextContent, box.LastElementChild!.TextContent));
    }

    [Fact]
    public void ItsDaysAndNumbersAreWrittenInTheReadersLanguage()
    {
        var (was, wasUi) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ko-KR");
        try
        {
            Assert.Equal("10월 21일", Card(new GraphLine("PUMBILITY", [1, 2, 3])).Find(".numbers tbody th").TextContent);
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es-ES");
            Assert.Equal("17.737,55", Card(new GraphLine("PUMBILITY", [1, 2, 17737.55])).Find(".numbers tbody td").TextContent);
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (was, wasUi);
        }
    }

    private IRenderedComponent<GraphCard> Card(params GraphLine[] lines) =>
        RenderComponent<GraphCard>(p => p.Add(c => c.Title, "PUMBILITY").Add(c => c.Answer, "Up 397 since 29 July.").Add(c => c.Help, "Your PUMBILITY at the end of each week.").AddChildContent<LineGraph>(g => Fill(g, lines)));

    private static void Fill(ComponentParameterCollectionBuilder<LineGraph> graph, params GraphLine[] lines) =>
        graph.Add(g => g.Label, "PUMBILITY, by week").Add(g => g.Series, lines).Add(g => g.XAxis, Weeks).Add(g => g.YAxis, Worth);
}
