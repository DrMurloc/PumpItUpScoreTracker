using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Events;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.Randomizer;
using ScoreTracker.Web.Pages.Tools;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class LiveDrawTests : RandomizerTestBase
{
    private static readonly string[] Seven = Enumerable.Range(1, 6).Select(i => $"Song 20 {i} S20").Append("Tune 21 1 D21").ToArray();

    private readonly Dictionary<Guid, DrawDto> _draws = [];
    private readonly Guid _tournament = Guid.NewGuid();
    private int _reads;

    public LiveDrawTests()
    {
        Toggles.Set(FeatureToggle.Randomizer, FeatureState.Live);
        Mediator.Setup(m => m.Send(It.IsAny<GetDrawBySlugQuery>(), It.IsAny<CancellationToken>())).Returns((IRequest<DrawDto?> asked, CancellationToken _) =>
        {
            _reads++;
            return Task.FromResult(_draws.GetValueOrDefault(((GetDrawBySlugQuery)asked).Slug));
        });
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).Returns(async (IRequest<IEnumerable<Chart>> asked, CancellationToken cancelled) =>
            (await Mediator.Object.Send(new FindChartsQuery(((GetChartsQuery)asked).Mix, "", null), cancelled)).Charts!.Where(chart => ((GetChartsQuery)asked).ChartIds!.Contains(chart.Id)));
        Mediator.Setup(m => m.Send(It.IsAny<GetTournamentDrawsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _draws.Values.Where(draw => draw.TournamentId == _tournament).ToArray());
    }

    [Theory]
    [InlineData("Friday Bracket, Quarterfinal 2", "PlayerTwo vs PlayerThree", "Friday Bracket, Quarterfinal 2")]
    [InlineData(null, "PlayerTwo", "Live Draw")]
    [InlineData(null, null, "Live Draw")]
    [Trait("Verifies", "SPECTATE-002")]
    [Trait("Verifies", "SPECTATE-003")]
    [Trait("Verifies", "SPECTATE-004")]
    public void APlayersOwnDrawShowsItsMatchAndNothingToPress(string? name, string? who, string heading)
    {
        var draw = Lies(AKept(MixEnum.Phoenix2, null, Seven) with { Name = name, WhosPlaying = who });
        Mark(draw, 3, DrawCardState.Vetoed);
        Mark(draw, 0, DrawCardState.Protected);

        var page = Watch(draw.Slug);

        Assert.Equal((heading, "LIVE", "Phoenix 2 · 7 cards"), (page.Find("h1").TextContent, page.Find(".piu-tag").TextContent.Trim(), page.Find(".piu-lede").TextContent));
        Assert.Equal(who, page.FindAll(".who").SingleOrDefault()?.TextContent);
        Assert.Equal(["Song 20 1 (protected)", "Song 20 2", "Song 20 3", "Song 20 4 (vetoed)", "Song 20 5", "Song 20 6", "Tune 21 1"], InPlay(page));
        Assert.Empty(page.FindAll(".rz-modes, .piu-dock, .rz-out, .piu-chips"));
        Assert.Equal("tile", page.Find(".rz-field > li").GetAttribute("data-look"));
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-004")]
    [Trait("Verifies", "RAND-031")]
    public void ClearedChartsStandUnderTheOthersWithoutAPress()
    {
        var draw = Lies(AKept(MixEnum.Phoenix2, null, Seven));
        Mark(draw, 1, DrawCardState.Cleared);

        var page = Watch(draw.Slug);

        Assert.Equal(6, InPlay(page).Length);
        Assert.Equal(["Song 20 2"], OutOfIt(page));
        Assert.StartsWith("Vetoed", page.Find(".rz-out p").TextContent);
        Assert.DoesNotContain("Press one to restore it", page.Markup);
        Assert.Empty(page.FindAll(".rz-out button"));
        Assert.Equal("Phoenix 2 · 7 cards", page.Find(".piu-lede").TextContent);
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-004")]
    public void ACardWhoseChartIsNotInTheMixIsLeftOut()
    {
        var draw = AKept(MixEnum.Phoenix2, null, "Song 20 1 S20", "Song 20 2 S20");
        Lies(draw with { Cards = [draw.Cards[0], draw.Cards[1] with { ChartId = Guid.NewGuid() }] });

        var page = Watch(draw.Slug);

        Assert.Equal("Song 20 1", InPlay(page).Single());
        Assert.Equal("Phoenix 2 · 1 card", page.Find(".piu-lede").TextContent);
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-004")]
    public void SixPlacesStandThereWhileItLoads()
    {
        var answer = new TaskCompletionSource<DrawDto?>();
        Mediator.Setup(m => m.Send(It.IsAny<GetDrawBySlugQuery>(), It.IsAny<CancellationToken>())).Returns(answer.Task);

        var page = RenderComponent<RandomizerSpectate>(p => p.Add(s => s.Slug, Guid.NewGuid()));

        Assert.Equal(6, page.FindAll(".piu-loading .shapes > *").Sum(shapes => Math.Max(1, shapes.ChildElementCount)));
        answer.SetResult(null);
        page.WaitForAssertion(() => Assert.Contains("This draw doesn't exist", page.Markup));
        Assert.Contains("Check the link, or ask whoever shared it for a fresh one.", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-004")]
    public void ADrawWithoutCardsSaysSo()
    {
        var draw = Lies(AKept(MixEnum.Phoenix2, null));

        Assert.Contains("No cards drawn yet — hang tight.", Watch(draw.Slug).Markup);
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-005")]
    public async Task APressOnACardOpensItsDetailsOnTheDrawsMix()
    {
        var draw = Lies(AKept(MixEnum.Phoenix2, null, Seven));
        var page = Watch(draw.Slug);

        await page.FindAll(".rz-field > li a, .rz-field > li button")[1].ClickAsync(new MouseEventArgs());

        var details = page.FindComponent<ChartDetailsDialog>().Instance;
        Assert.Equal((true, "Song 20 2", MixEnum.Phoenix2), (details.Visible, details.Chart!.Song.Name.ToString(), details.Mix));
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-001")]
    [Trait("Verifies", "SPECTATE-006")]
    public async Task EveryChangeShowsByItself()
    {
        var draw = Lies(AKept(MixEnum.Phoenix2, null, Seven));
        var page = Watch(draw.Slug);

        Lies(draw = draw with { Name = "Finals", WhosPlaying = "PlayerTwo vs PlayerThree" });
        await ChangedAsync(draw);
        page.WaitForAssertion(() => Assert.Equal(("Finals", "PlayerTwo vs PlayerThree"), (page.Find("h1").TextContent, page.Find(".who").TextContent)));

        draw = Mark(draw, 2, DrawCardState.Vetoed);
        await ChangedAsync(draw);
        page.WaitForAssertion(() => Assert.Equal("Song 20 3 (vetoed)", InPlay(page)[2]));

        draw = Mark(draw, 2, DrawCardState.Cleared);
        await ChangedAsync(draw);
        page.WaitForAssertion(() => Assert.Equal((6, "Song 20 3"), (InPlay(page).Length, OutOfIt(page).Single())));

        draw = Mark(draw, 2, DrawCardState.None);
        await ChangedAsync(draw);
        page.WaitForAssertion(() => Assert.Equal("Song 20 3", InPlay(page)[2]));

        Lies(draw = draw with { Cards = [draw.Cards[1], draw.Cards[0], new DrawCardDto(Guid.NewGuid(), Charts.IdOf("Tune 22 1 D22"), 3, DrawCardState.None)] });
        Lies(draw = draw with { Cards = draw.Cards.Select((card, i) => card with { Order = i + 1 }).ToArray() });
        await ChangedAsync(draw);
        page.WaitForAssertion(() => Assert.Equal(["Song 20 2", "Song 20 1", "Tune 22 1"], InPlay(page)));

        Lies(AKept(MixEnum.Phoenix2, null, "Song 15 1 S15") with { Id = draw.Id, Slug = draw.Slug });
        await ChangedAsync(draw);
        page.WaitForAssertion(() => Assert.Equal(("Song 15 1", "Live Draw"), (InPlay(page).Single(), page.Find("h1").TextContent)));
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-006")]
    public async Task SomebodyElsesDrawLoadsNothingAgainAndNobodyWaitsForThisPage()
    {
        var (own, other) = (Lies(AKept(MixEnum.Phoenix2, null, Seven)), Lies(AKept(MixEnum.Phoenix2, null, Seven)));
        var page = Watch(own.Slug);
        var before = _reads;
        await ChangedAsync(other);
        Assert.Equal(before, _reads);

        var answer = new TaskCompletionSource<DrawDto?>();
        Mediator.Setup(m => m.Send(It.IsAny<GetDrawBySlugQuery>(), It.IsAny<CancellationToken>())).Returns(answer.Task);
        for (var press = 0; press < 5; press++) await ChangedAsync(own).WaitAsync(TimeSpan.FromSeconds(5));

        var marked = own with { Cards = [own.Cards[0] with { State = DrawCardState.Vetoed }] };
        answer.SetResult(marked);
        page.WaitForAssertion(() => Assert.Equal(["Song 20 1 (vetoed)"], InPlay(page)));
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-003")]
    [Trait("Verifies", "SPECTATE-007")]
    public async Task ATournamentsMatchesAreTabsAlsoTwoOfOneName()
    {
        var (first, twin, third) = (AMatch("Round 1"), AMatch("Round 1"), AMatch("Round 2"));

        var page = Watch(first.Slug);

        Assert.Equal(("Live Draw", "Round 1 · Phoenix 2 · 7 cards"), (page.Find("h1").TextContent, page.Find(".piu-lede").TextContent));
        Assert.Equal(["Round 1", "Round 1", "Round 2"], TabsOn(page));
        Assert.Equal([$"/Randomizer/Live/{twin.Slug}", $"/Randomizer/Live/{third.Slug}"], page.FindAll(".piu-chips a:not([aria-current])").Select(tab => tab.GetAttribute("href")));
        Assert.Single(page.FindAll(".piu-chips a[aria-current]"));

        Lies(third with { Name = "Grand Final" });
        await ChangedAsync(third);
        page.WaitForAssertion(() => Assert.Equal(["Round 1", "Round 1", "Grand Final"], TabsOn(page)));
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-003")]
    [Trait("Verifies", "SPECTATE-007")]
    public void AMatchIsHeadedByItsTournamentAndOneAloneHasNoTabs()
    {
        var match = AMatch("Grand Final");
        Mediator.Setup(m => m.Send(It.Is<GetTournamentQuery>(asked => asked.TournamentId == _tournament), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TournamentConfiguration(_tournament, "Example Cup", new ScoringConfiguration(), false, false));

        var page = Watch(match.Slug);

        Assert.Equal(("Example Cup", "Grand Final · Phoenix 2 · 7 cards"), (page.Find("h1").TextContent, page.Find(".piu-lede").TextContent));
        Assert.Empty(TabsOn(page));
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-008")]
    public async Task WhenTheMatchOnViewIsDeletedTheNextOneShowsAndAfterTheLastTheMessage()
    {
        var (first, second) = (AMatch("Round 1"), AMatch("Round 2"));
        var page = Watch(first.Slug);

        _draws.Remove(first.Slug);
        await ChangedAsync(first);
        page.WaitForAssertion(() => Assert.EndsWith($"/Randomizer/Live/{second.Slug}", Services.GetRequiredService<NavigationManager>().Uri));
        page.SetParametersAndRender(p => p.Add(s => s.Slug, second.Slug));
        page.WaitForAssertion(() => Assert.StartsWith("Round 2", page.Find(".piu-lede").TextContent));

        _draws.Remove(second.Slug);
        await ChangedAsync(second);
        page.WaitForAssertion(() => Assert.Contains("This draw doesn't exist", page.Markup));
    }

    [Fact]
    public void WithoutTheToggleTheLivePageIsTodays()
    {
        Toggles.Set(FeatureToggle.Randomizer, FeatureState.Dark);
        var draw = Lies(AKept(MixEnum.Phoenix2, null, Seven));
        Mark(draw, 0, DrawCardState.Cleared);

        var page = RenderComponent<RandomizerSpectate>(p => p.Add(s => s.Slug, draw.Slug));

        Assert.Empty(page.FindComponents<LiveDraw>());
        Assert.Equal(7, page.FindAll(".rand-grid > *").Count);
        Assert.Equal(DrawCardState.Cleared, page.FindComponents<DrawCardTile>()[0].Instance.State);
        Assert.Contains("Vetoed", page.FindComponents<DrawCardTile>()[0].Markup);
    }

    private DrawDto Lies(DrawDto draw) => _draws[draw.Slug] = draw;

    private DrawDto AMatch(string name) => Lies(AKept(MixEnum.Phoenix2, null, Seven) with { TournamentId = _tournament, Name = name });

    private DrawDto Mark(DrawDto draw, int card, DrawCardState state) => Lies(_draws[draw.Slug] with { Cards = _draws[draw.Slug].Cards.Select((one, i) => i == card ? one with { State = state } : one).ToArray() });

    private Task ChangedAsync(DrawDto draw) => new DrawUpdatedUiBridge(Services.GetRequiredService<IUiNotificationHub>()).Handle(new DrawUpdatedEvent(draw.Id, draw.Slug), CancellationToken.None);

    private IRenderedComponent<RandomizerSpectate> Watch(Guid slug)
    {
        var page = RenderComponent<RandomizerSpectate>(p => p.Add(s => s.Slug, slug));
        page.WaitForElement(".rz-watch h1, .rz-watch .piu-empty");
        return page;
    }

    private static string[] TabsOn(IRenderedFragment page) => page.FindAll(".piu-chips > *").Select(tab => tab.TextContent.Trim()).ToArray();
}
