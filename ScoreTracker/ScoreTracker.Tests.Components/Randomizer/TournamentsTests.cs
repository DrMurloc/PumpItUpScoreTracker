using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.EventCompetition.Contracts.Commands;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Randomizer;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class TournamentsTests : RandomizerTestBase
{
    private readonly List<ActiveMatches> _active = [];
    private readonly List<TournamentRoleListing> _all = [];

    private Task _line = Task.CompletedTask;

    public TournamentsTests()
    {
        Answer<GetMyTournamentsQuery, IEnumerable<TournamentRoleListing>>(async (_, _) =>
        {
            await _line;
            return _all;
        });
        Answer<GetActiveMatchesQuery, IReadOnlyList<ActiveMatches>>((asked, _) => Task.FromResult<IReadOnlyList<ActiveMatches>>(_active.Where(one => asked.Tournaments.Contains(one.TournamentId)).ToArray()));
        Mediator.Setup(m => m.Send(It.IsAny<CreateUnlistedTournamentCommand>(), It.IsAny<CancellationToken>())).Returns(() => _line);
    }

    [Fact]
    [Trait("Verifies", "TOURN-010")]
    public async Task TheWindowListsTheOnesAPlayerRunsTheLastOneTheyJoinedFirst()
    {
        SignIn();
        Runs("Bumble Bee Brawl", TournamentRole.HeadTournamentOrganizer);
        var friday = Runs("Friday Bracket", TournamentRole.Assistant, active: 4);
        Runs("Example League", TournamentRole.TournamentOrganizer, active: 1);
        var page = Page();

        await TurnAsync(page, Tournaments.Name, true);

        Assert.Equal(["Example League Role: TO 1 active", "Friday Bracket Assistant 4 active", "Bumble Bee Brawl Head TO "], page.FindAll("#rz-runs .piu-listrow").Select(row => $"{row.QuerySelector(".title")!.TextContent} {row.QuerySelector(".end")!.TextContent} {row.QuerySelector(".note")?.TextContent}"));
        Assert.Equal($"/Tournament/{friday}", page.FindAll("#rz-runs a.title")[1].GetAttribute("href"));
        Assert.Equal("Only people with a link see it", page.Find("#rz-runs section .note").TextContent);
    }

    [Fact]
    [Trait("Verifies", "TOURN-010")]
    [Trait("Verifies", "TOURN-011")]
    public void AVisitorIsOfferedNoneAndAskedForNothing()
    {
        var page = Page();

        Assert.DoesNotContain("Tournaments", page.Markup);
        Assert.Empty(page.FindAll("#rz-runs, .rz-way"));
        Mediator.Verify(m => m.Send(It.IsAny<GetMyTournamentsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "TOURN-002")]
    [Trait("Verifies", "RAND-029")]
    public async Task CreatePressedTwiceMakesOneTournamentAndOpensIt()
    {
        SignIn();
        var page = Page();
        await TurnAsync(page, Tournaments.Name, true);

        await CreateAsync(page, "  ");
        Assert.Equal("Give it a name.", page.Find("#rz-runs .error").TextContent.Trim());
        var made = new TaskCompletionSource();
        _line = made.Task;
        var (first, second) = (CreateAsync(page, "  Saturday Bracket  "), PressCreateAsync(page));
        made.SetResult();
        await Task.WhenAll(first, second);
        await PressCreateAsync(page);

        var asked = Mediator.Invocations.Select(call => call.Arguments[0]).OfType<CreateUnlistedTournamentCommand>().Single();
        Assert.Equal("Saturday Bracket", asked.Name.ToString());
        Assert.EndsWith($"/Tournament/{asked.TournamentId}", Services.GetRequiredService<FakeNavigationManager>().Uri);
    }

    [Fact]
    [Trait("Verifies", "TOURN-011")]
    public void ALineLeadsToTheTournamentWhoseMatchesChangedLastAndThePageDoesNotWaitForIt()
    {
        SignIn();
        Runs("Bumble Bee Brawl", TournamentRole.HeadTournamentOrganizer, active: 7, minutesAgo: 9);
        var friday = Runs("Friday Bracket", TournamentRole.Assistant, active: 4, minutesAgo: 2);
        Runs("Example League", TournamentRole.TournamentOrganizer);
        var answers = new TaskCompletionSource();
        _line = answers.Task;

        var page = Page();
        Assert.NotEmpty(page.FindAll(".rz-draw button"));
        Assert.Empty(page.FindAll(".rz-way"));
        answers.SetResult();

        page.WaitForAssertion(() => Assert.Equal(("Friday Bracket", "4 active", $"/Tournament/{friday}"),
            (page.Find(".rz-way b").TextContent, page.Find(".rz-way small").TextContent, page.Find(".rz-way").GetAttribute("href"))));
    }

    [Fact]
    [Trait("Verifies", "TOURN-011")]
    public async Task InMatchModeThereIsNoLineAndWithoutARoleOneQuestionIsAll()
    {
        SignIn();
        var page = Page();
        Mediator.Verify(m => m.Send(It.IsAny<GetMyTournamentsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<GetActiveMatchesQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Empty(page.FindAll(".rz-way"));

        var quiet = Runs("Example League", TournamentRole.Assistant);
        Assert.Empty(Page().FindAll(".rz-way"));
        _active.Add(new ActiveMatches(quiet, 1, Clock.Now));
        page = await PageOfAsync("3 level = S15");
        page.WaitForElement(".rz-way");
        await StartAMatchAsync(page, "Finals");
        Assert.True(page.Find(".rz:has(.rz-way)").HasAttribute("hidden"));
    }

    private Guid Runs(string name, TournamentRole role, int active = 0, int minutesAgo = 0)
    {
        var id = Guid.NewGuid();
        _all.Add(new TournamentRoleListing(id, name, role, true));
        if (active > 0) _active.Add(new ActiveMatches(id, active, Clock.Now.AddMinutes(-minutesAgo)));
        return id;
    }

    private static async Task CreateAsync(IRenderedFragment page, string name)
    {
        await page.Find("#rz-runs input").ChangeAsync(new ChangeEventArgs { Value = name });
        await PressCreateAsync(page);
    }

    private static Task PressCreateAsync(IRenderedFragment page) => page.Find("#rz-runs .rz-pair > .piu-btn").ClickAsync(new MouseEventArgs());
}
