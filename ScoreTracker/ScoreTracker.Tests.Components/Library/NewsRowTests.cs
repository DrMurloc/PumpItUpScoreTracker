using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class NewsRowTests : ComponentTestBase
{
    private static readonly DateTimeOffset OnThursday = new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    private static readonly NewsEntry OnDigitalis = new(SampleOpenBoard.Chart, new ScoreEntry(PhoenixScore.From(966_481), PhoenixPlate.TalentedGame), "?chart=s21") { Place = 8, Of = 19 };

    [Fact]
    public void OneEntryIsALineThatLeadsToItsBoardWithItsPlaceAndWhen()
    {
        var row = Draw([OnDigitalis]);

        Assert.Equal(("?chart=s21", "Digitalis"), (row.Find("a.on").GetAttribute("href"), row.Find("a.on > .name").TextContent));
        Assert.Equal(("966,481", "Weekly Charts: #8 of 19 · Thursday"), (row.Find(".piu-score > .n").TextContent, row.Find(".end > small").TextContent));
        Assert.Equal(("rival", false), (row.Find("li").GetAttribute("data-mark"), row.Find("li").HasAttribute("data-run")));
        Assert.Empty(row.FindAll(".run, .end b"));
    }

    [Fact]
    public void WordsStandInPlaceOfThePlace()
    {
        Assert.Equal(("Passed you", "Passed you · Thursday"), (Draw([OnDigitalis], "Passed you").Find(".end b").TextContent, Draw([OnDigitalis], "Passed you").Find(".end > small").TextContent));
    }

    [Fact]
    public void SeveralFromOneImportAreAKeyEach()
    {
        var row = Draw([OnDigitalis, OnDigitalis with { Chart = SampleCharts.Dancing, Place = 1, Href = "?chart=s20" }]);

        Assert.Equal([("?chart=s21", "Single 21", "Digitalis, ", "#8"), ("?chart=s20", "Single 20", "Dancing, ", "#1")], row.FindAll("a.one").Select(key => (key.GetAttribute("href"), key.QuerySelector("img")!.GetAttribute("alt"), key.QuerySelector(".piu-hide")!.TextContent, key.Children.Last().TextContent)));
        Assert.Equal("Weekly Charts: 2 boards · Thursday", row.Find(".end").TextContent.Trim());
        Assert.Equal("", row.Find("li").GetAttribute("data-run"));
        Assert.Empty(row.FindAll(".on, .piu-score"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-001")]
    public void ABrokenRunHasNoPlate()
    {
        var row = Draw([OnDigitalis with { Score = new ScoreEntry(PhoenixScore.From(897_482), ScoreResult.Broken) }]);

        Assert.Equal("Broken", row.Find(".broken").TextContent);
        Assert.Empty(row.FindAll(".piu-plate"));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-013")]
    [InlineData("everyone", "both", "Rival, In your communities")]
    [InlineData("rivals", "community", "In your communities")]
    [InlineData("owls", "rival", "Rival")]
    [InlineData("states", null, "")]
    public void InAGroupItGoesWithoutTheGroupsOwnSignAndIsThereOnlyInTheGroupsThePlayerIsIn(string picked, string? tint, string signs)
    {
        var groups = new PlayerGroups(new[] { "everyone", "rivals", "owls", "states" }.Select(id => new PlayerGroup(id, id)).ToArray(), picked);

        var row = RenderComponent<NewsRow>(p => p.Add(n => n.Player, SamplePlayers.Twistr).Add(n => n.Entries, [OnDigitalis]).Add(n => n.At, OnThursday).Add(n => n.Groups, groups)
            .Add(n => n.MarkIn, new Dictionary<string, PlayerMark> { ["everyone"] = PlayerMark.Both, ["rivals"] = PlayerMark.Community, ["owls"] = PlayerMark.Rival }));

        Assert.Equal(("everyone rivals owls", tint == null), (row.Find("li").GetAttribute("data-whose"), row.Find("li").HasAttribute("hidden")));
        if (tint != null) Assert.Equal(tint, row.Find("li").GetAttribute("data-mark"));
        Assert.Equal(signs, string.Join(", ", row.FindAll(".piu-sign:not([hidden]) > svg").Where(_ => tint != null).Select(sign => sign.GetAttribute("aria-label"))));
    }

    private IRenderedComponent<NewsRow> Draw(IReadOnlyList<NewsEntry> entries, string? says = null) => RenderComponent<NewsRow>(p => p.Add(n => n.Player, SamplePlayers.Twistr).Add(n => n.Mark, PlayerMark.Rival)
        .Add(n => n.Entries, entries).Add(n => n.At, OnThursday).Add(n => n.Says, says));
}
