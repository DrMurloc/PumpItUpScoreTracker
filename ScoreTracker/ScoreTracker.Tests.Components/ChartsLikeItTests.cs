using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Queries;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components;
using Xunit;
using static ScoreTracker.Web.Components.ChartDetailsDialog;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Tests.Components;

public sealed class ChartsLikeItTests : OneChartTestBase
{
    private static readonly Chart Kugutsu = Named("Kugutsu", 21);
    private static readonly Chart Paradoxx = Named("Paradoxx", 21);
    private static readonly Chart Sarabande = Named("Sarabande", 19);

    [Fact]
    [Trait("Verifies", "SIMILAR-015")]
    [Trait("Verifies", "SIMILAR-005")]
    public void EachIsARowWithTheirScoreHowAlikeItIsAndWhatTheyShare()
    {
        TheirBestIs(Best(984_156));
        Mediator.Setup(m => m.Send(new GetPhoenixRecordsQuery(Owner.Id, MixEnum.Phoenix2, true), It.IsAny<CancellationToken>())).ReturnsAsync([Best(962_316, on: Paradoxx), Best(901_000, isBroken: true, on: Kugutsu), Best(1_000_000)]);
        Mediator.Setup(m => m.Send(It.Is<GetPeerStandingsQuery>(q => q.ChartIds.Contains(Paradoxx.Id)), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, PeerStanding> { [Paradoxx.Id] = new(30, 26, 10, 0, 0, [], null) });
        AreAlike((Paradoxx, .814), (Kugutsu, .67), (Sarabande, .55), (Named("Under the floor", 20), .549));
        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.ChartIds!.Contains(Sarabande.Id)), It.IsAny<CancellationToken>())).ReturnsAsync([Paradoxx, Kugutsu with { Song = Kugutsu.Song with { Duration = TimeSpan.FromSeconds(100) } }]);

        var dialog = OpenOn(DetailsTab.Stats);

        var rows = Rows(dialog);
        Assert.Equal(["Paradoxx", "Kugutsu"], rows.Select(row => row.QuerySelector(".name")!.FirstChild!.TextContent));
        Assert.Equal(["962,316", "901,000"], rows.Select(row => row.QuerySelector(".piu-score .n")!.TextContent));
        Assert.Single(dialog.FindAll(".like button.piu-score"));
        Assert.Equal(["81% alike", "Matched on", "Brackets 50%", "Runs 30%", "Jumps 20%"], rows[0].QuerySelector(".same > span")!.Children.Select(Plain));
        Assert.Equal("NPS 9.8 → 11.7", Plain(rows[1].QuerySelectorAll(".same > span")[1]));
        Mediator.Verify(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<GetChartStepAnalysesQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-015")]
    public void WithOnlyChartsUnderTheFloorItSaysThereAreNone()
    {
        AreAlike((Kugutsu, .54));

        var dialog = OpenOn(DetailsTab.Stats);

        Assert.Empty(Rows(dialog));
        Assert.Equal("No similar charts for this one yet.", Plain(dialog, ".like > .cd-note"));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-015")]
    public void AVisitorSeesThemWithoutAScoreAndWithoutABookmark()
    {
        AreAlike((Kugutsu, .67));

        var row = Rows(OpenOn(DetailsTab.Stats)).Single();

        Assert.DoesNotContain("Not played", Plain(row));
        Assert.Empty(row.QuerySelectorAll(".piu-score, .piu-iconbtn"));
        Mediator.Verify(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-017")]
    [Trait("Verifies", "SIMILAR-015")]
    public async Task APressShowsThatChartWholeAndBackIsTheOneThePageOpenedWithNothingAskedAgain()
    {
        TheirBestIs(Best(984_156));
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([Best(912_345, on: Kugutsu)]);
        Mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordQuery>(q => q.ChartId == Kugutsu.Id), It.IsAny<CancellationToken>())).ReturnsAsync(Best(912_345, on: Kugutsu));
        AreAlike((Kugutsu, .67));
        AreAlike(Kugutsu, (Sarabande, .9));
        var dialog = OpenOn(DetailsTab.Stats, more: p => p.Add(d => d.OfficialPlace, 17));
        Assert.Empty(dialog.FindAll(".where, .piu-walk"));

        await PressAsync(dialog, "Kugutsu");
        Assert.StartsWith("Back to 1950", Plain(dialog, ".titles"));
        Assert.Equal(("Kugutsu", "Stats"), (NameOf(dialog), OpenTab(dialog)));
        Assert.Contains("912,345", Plain(dialog, ".cd-yours"));
        Assert.DoesNotContain("Popularity overall", Plain(dialog, "[data-panel=Stats]"));
        Assert.Equal([true, true], dialog.FindAll(".where, .piu-walk").Select(way => way.HasAttribute("data-leaves")));

        await PressAsync(dialog, "Sarabande");
        await dialog.FindAll("[role=tab]").Single(tab => Plain(tab) == "Scores").ClickAsync(new MouseEventArgs());
        Assert.Equal(("Sarabande", "Back to 1950"), (NameOf(dialog), Plain(dialog, ".where")));

        Mediator.Invocations.Clear();
        await dialog.Find(".piu-walk").ClickAsync(new MouseEventArgs());

        Assert.Equal(("1950", "Stats"), (NameOf(dialog), OpenTab(dialog)));
        Assert.Contains("984,156", Plain(dialog, ".cd-yours"));
        Assert.Contains("Popularity overall", Plain(dialog, "[data-panel=Stats]"));
        Assert.Empty(dialog.FindAll(".where, .piu-walk"));
        Assert.Empty(Mediator.Invocations);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-017")]
    public async Task TheChartItStartedFromAmongTheOthersIsTheWayBack()
    {
        AreAlike((Kugutsu, .67));
        AreAlike(Kugutsu, (NineteenFifty, .67));
        var dialog = OpenOn(DetailsTab.Stats);
        await PressAsync(dialog, "Kugutsu");

        await PressAsync(dialog, "1950");

        Assert.Equal("1950", NameOf(dialog));
        Assert.Empty(dialog.FindAll(".where"));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-017")]
    [InlineData(false, "1950")]
    [InlineData(true, "Paradoxx")]
    public async Task ClosingItOrAnotherChartOfThePageEndsTheStep(bool isAnotherChart, string shown)
    {
        AreAlike((Kugutsu, .67));
        var dialog = OpenOn(DetailsTab.Stats);
        await PressAsync(dialog, "Kugutsu");

        if (isAnotherChart) dialog.SetParametersAndRender(p => p.Add(d => d.Chart, Paradoxx));
        else foreach (var isOpen in new[] { false, true }) dialog.SetParametersAndRender(p => p.Add(d => d.Visible, isOpen));

        Assert.Equal(shown, NameOf(dialog));
        Assert.Empty(dialog.FindAll(".where"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-001")]
    public async Task HalfWrittenWordsKeepTheReaderWhereTheyAre()
    {
        SignIn();
        JSInterop.Setup<bool>("PIU.stays", _ => true).SetResult(true);
        AreAlike((Kugutsu, .67));
        var dialog = OpenOn(DetailsTab.Stats);

        await PressAsync(dialog, "Kugutsu");

        Assert.Equal("1950", NameOf(dialog));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-016")]
    [Trait("Verifies", "CHARTS-021")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ABookmarkInARowAndTheOneAtTheFootAreTheSame(bool doesThePageKeepThem)
    {
        SignIn();
        var told = new List<ChartListed>();
        Mediator.Setup(m => m.Send(It.IsAny<GetSavedChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([new SavedChartRecord(ChartListType.Favorite, Kugutsu.Id)]);
        AreAlike((Kugutsu, .67));
        var dialog = OpenOn(DetailsTab.Stats, more: p =>
        {
            if (doesThePageKeepThem) p.Add(d => d.IsToDo, true).Add(d => d.OnToDo, _ => { }).Add(d => d.OnListed, told.Add);
        });

        await Rows(dialog).Single().QuerySelector(".piu-iconbtn")!.ClickAsync(new MouseEventArgs());
        Assert.Equal("true", Rows(dialog).Single().QuerySelector(".piu-iconbtn")!.GetAttribute("aria-pressed"));
        await PressAsync(dialog, "Kugutsu");

        Assert.Equal(["true", "true"], dialog.FindAll(".cd-acts .piu-iconbtn").Select(button => button.GetAttribute("aria-pressed")));
        Assert.Equal(doesThePageKeepThem ? [new ChartListed(Kugutsu.Id, ChartListType.ToDo, true)] : [], told);
        Mediator.Verify(m => m.Send(new SaveChartToListCommand(ChartListType.ToDo, Kugutsu.Id), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<GetSavedChartsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static IReadOnlyList<AngleSharp.Dom.IElement> Rows(IRenderedFragment dialog) => dialog.FindAll(".like .piu-chartrow").ToArray();

    private static Task PressAsync(IRenderedFragment dialog, string song) => dialog.FindAll(".like .piu-chartrow .name").Single(name => name.FirstChild!.TextContent == song).ClickAsync(new MouseEventArgs());

    private static string NameOf(IRenderedFragment dialog) => dialog.Find(".titles .page > span[translate=no]").TextContent;

    private static string OpenTab(IRenderedFragment dialog) => Plain(dialog, "[role=tab][aria-selected=true]");
}
