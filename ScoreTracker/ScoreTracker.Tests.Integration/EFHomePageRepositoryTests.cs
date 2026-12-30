using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.HomePage.Application;
using ScoreTracker.HomePage.Contracts.Commands;
using ScoreTracker.HomePage.Contracts.Queries;
using ScoreTracker.HomePage.Infrastructure;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFHomePageRepositoryTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private HomePageLayoutSaga _mine = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        var me = new User(await new TestDataSeeder(fixture.DbContextFactory).SeedUserAsync("NIGHTJAR"), "NIGHTJAR", true, null, new Uri("https://example.invalid/face.png"), null);
        _mine = new HomePageLayoutSaga(new EFHomePageRepository(fixture.DbContextFactory), Mock.Of<ICurrentUserAccessor>(user => user.User == me));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "HOME-011")]
    public async Task AWidgetThatTradedPlacesOrWentToTheEndIsThereWhenThePageIsReadAgain()
    {
        var page = await _mine.Handle(new CreateHomePageCommand("Home"), CancellationToken.None);
        var widgets = new List<Guid>();
        foreach (var type in new[] { "a", "b", "c" }) widgets.Add((await _mine.Handle(new AddHomePageWidgetCommand(page.Id, type, "1x1", null, "{}", 1), CancellationToken.None)).Id);

        await _mine.Handle(new SwapHomePageWidgetsCommand(widgets[0], widgets[2]), CancellationToken.None);
        Assert.Equal("c b a", await OrderAsync());

        await _mine.Handle(new MoveHomePageWidgetCommand(widgets[2], int.MaxValue), CancellationToken.None);
        Assert.Equal("b a c", await OrderAsync());
    }

    private async Task<string> OrderAsync() => string.Join(' ', Assert.Single(await _mine.Handle(new GetMyHomePagesQuery(), CancellationToken.None)).Widgets.OrderBy(widget => widget.Ordinal).Select(widget => widget.WidgetType));
}
