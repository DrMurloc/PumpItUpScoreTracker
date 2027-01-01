using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.HtmlRendering.Infrastructure;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Pages.Admin.Parts;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed partial class AdminPagesTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int TheMost = 10;

    private User _owner = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenix2ChartAsync("Conflict", 20, "Single");
        _owner = new User(await fixture.Seed.SeedOwnerAsync(), "Owner", true, null, new Uri("https://e2e-files.invalid/avatar.png"), null);
        foreach (var (name, kind) in new[] { ("process-pass-tier-list", "Job"), ("retry-webhook-deliveries", "Job"), ("count-scores", "Job"), ("Backfill max combos", "Press") }) await SeedACrashAsync(name, kind);
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlInterpolatedAsync($"INSERT scores.Tool (Id, OwnerUserId, Name, Visibility, Kind, AcceptsAllToolsShare, WebhookMode, CreatedAt) VALUES (NEWID(), {_owner.Id}, 'Example Tracker', 'Private', 'Integrated', 0, 'None', {DateTimeOffset.UtcNow})");
        await database.Database.ExecuteSqlRawAsync("INSERT scores.MixVersion (Id, MixId, Name, ReleaseDate, SortOrder) SELECT TOP 1 NEWID(), MixId, '1.04.0', '2026-12-23', 10 FROM scores.ChartMix; UPDATE place SET AddedInVersionId = version.Id FROM scores.ChartMix place JOIN scores.MixVersion version ON version.MixId = place.MixId;");
        await KeepTheCatalogAsync();
    }

    private async Task KeepTheCatalogAsync()
    {
        await using var visit = fixture.Site.CreateAsyncScope();
        await visit.ServiceProvider.GetRequiredService<IChartRepository>().GetCatalog();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [GeneratedRegex("""(?<=")/Search/Destinations/[^"\\]+""")]
    private static partial Regex TheSearchFile();

    private async Task SeedACrashAsync(string name, string kind, bool isATimeout = false)
    {
        var (what, message) = isATimeout ? ("Microsoft.Data.SqlClient.SqlException", "Execution Timeout Expired.") : ("System.Collections.Generic.KeyNotFoundException", $"The given key '{Guid.NewGuid()}' was not present in the dictionary.");
        var (ended, error) = (DateTimeOffset.UtcNow.AddMinutes(-5), $$"""[{"At":"2026-12-24T10:45:35+00:00","Step":"ScoreTracker.Example","After":"00:00:30","Kind":"{{what}}","Message":"{{message}}","Where":"","WentOn":false}]""");
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlInterpolatedAsync($"INSERT scores.Run (Id, Name, Kind, BeganAt, EndedAt, Outcome, Times, LongestMs, ErrorsJson, MoreCrashes, MoreWentOn) VALUES (NEWID(), {name}, {kind}, {ended.AddSeconds(-30)}, {ended}, 'Crashed', 1, 30000, {error}, 0, 0)");
    }

    private async Task<(string Page, IReadOnlyList<string> Statements)> OpenAsync<TPage>(string address, params (string Name, object? Value)[] values) where TPage : IComponent
    {
        await using var visit = fixture.Site.CreateAsyncScope();
        visit.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(_owner);
        ((IHostEnvironmentNavigationManager)visit.ServiceProvider.GetRequiredService<NavigationManager>()).Initialize("http://localhost/", $"http://localhost{address}");
        await using var circuit = new Circuit(visit.ServiceProvider);
        var page = "";
        var statements = await fixture.Statements.During(() => circuit.Dispatcher.InvokeAsync(async () =>
        {
            var root = circuit.BeginRenderingComponent(typeof(TPage), ParameterView.FromDictionary(values.ToDictionary(each => each.Name, each => each.Value)));
            await root.QuiescenceTask;
            page = root.ToHtmlString();
        }));
        return (page, statements);
    }

    private sealed class Circuit(IServiceProvider services) : StaticHtmlRenderer(services, NullLoggerFactory.Instance)
    {
        protected override RendererInfo RendererInfo => new("Server", true);

        protected override IComponent ResolveComponentForRenderMode(Type componentType, int? parentComponentId, IComponentActivator componentActivator, IComponentRenderMode renderMode) => componentActivator.CreateInstance(componentType);
    }

    private static void AssertTook(int expected, IReadOnlyList<string> statements)
    {
        Assert.True(statements.Count == expected, $"{statements.Count} statements, not {expected}:{Environment.NewLine}{string.Join(Environment.NewLine, statements)}");
        Assert.InRange(expected, 1, TheMost);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-001")]
    [Trait("Verifies", "ADMIN-005")]
    public async Task TheAdminHomeTakesTenStatementsWhenACrashMissedSomethingAndNineOnAnyOtherDay()
    {
        var (page, statements) = await OpenAsync<AdminHome>("/Admin");
        Assert.Contains("crashed", page);
        AssertTook(10, statements);

        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync()) await database.Database.ExecuteSqlRawAsync("DELETE scores.Run");
        await KeepTheCatalogAsync();
        (page, statements) = await OpenAsync<AdminHome>("/Admin");
        Assert.Contains("Azure isn’t answering", WebUtility.HtmlDecode(page));
        AssertTook(9, statements);
    }

    [Theory]
    [Trait("Verifies", "ADMIN-007")]
    [Trait("Verifies", "ADMIN-023")]
    [InlineData("Imports", 7)]
    [InlineData("Boards", 4)]
    [InlineData("Charts", 6)]
    [InlineData("Ratings", 3)]
    [InlineData("TierLists", 3)]
    [InlineData("Events", 2)]
    [InlineData("Tools", 8)]
    [InlineData("Discord", 5)]
    [InlineData("Players", 4)]
    [InlineData("Site", 7)]
    public async Task APartsPageTakesAtMostTen(string part, int expected)
    {
        var (page, statements) = await OpenAsync<PartPage>($"/Admin/{part}", ("Part", part));

        Assert.Contains("ad-two", page);
        if (part == "Charts") Assert.Contains("1.04.0 has none yet", page);
        AssertTook(expected, statements);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-008")]
    public async Task TheDatabasesPageTakesThreeStatementsAndWithTheSitesPageInItsPlaceTen()
    {
        var (page, statements) = await OpenAsync<DatabasePage>(AdminParts.TheDatabase);
        Assert.Contains("piu-daywall", page);
        AssertTook(10, statements);

        await SeedACrashAsync("rollup-season-stats", "Job", true);
        (page, statements) = await OpenAsync<DatabasePage>(AdminParts.TheDatabase);
        Assert.Contains("What it took with it", page);
        AssertTook(3, statements);
    }

    [Theory]
    [Trait("Verifies", "ADMIN-018")]
    [InlineData("TierLists", "process-pass-tier-list", 4)]
    [InlineData("Tools", "retry-webhook-deliveries", 5)]
    public async Task AJobsPageTakesAtMostTen(string part, string job, int expected)
    {
        var (page, statements) = await OpenAsync<JobPage>($"/Admin/{part}/{job}", ("Part", part), ("Job", job));

        Assert.Contains("Crashed", page);
        AssertTook(expected, statements);
    }

    [Theory]
    [Trait("Verifies", "NAV-017")]
    [Trait("Verifies", "NAV-030")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task NothingAnybodyElseIsSentNamesAnAdminPage(bool isSignedIn)
    {
        using var visitor = fixture.NewVisitor();
        if (isSignedIn) await visitor.SignInAsync(await fixture.Seed.SeedUserAsync("PLAYERONE"));

        var page = await visitor.ReadAsync("/WeeklyCharts");
        var file = TheSearchFile().Match(page).Value;

        Assert.DoesNotContain("admin", page, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("tool-review", page);
        Assert.NotEmpty(file);
        Assert.DoesNotContain("/Admin", await visitor.ReadAsync(file), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Verifies", "NAV-030")]
    public async Task TheMaintainersPageHasTheWayThereAndTheirSearchFileDoesNotNameIt()
    {
        using var maintainer = fixture.NewVisitor();
        await maintainer.SignInAsync(_owner.Id);

        var page = await maintainer.ReadAsync("/WeeklyCharts");

        Assert.Contains("href=\"/Admin/Ratings\"", page);
        Assert.DoesNotContain("/Admin", await maintainer.ReadAsync(TheSearchFile().Match(page).Value), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [Trait("Verifies", "NAV-017")]
    [Trait("Verifies", "ADMIN-002")]
    [InlineData("/Admin", HttpStatusCode.Redirect, HttpStatusCode.OK)]
    [InlineData("/Admin/Charts", HttpStatusCode.Redirect, HttpStatusCode.OK)]
    [InlineData("/Admin/Ratings", HttpStatusCode.Redirect, HttpStatusCode.OK)]
    [InlineData("/Admin/Ratings/rollup-season-stats", HttpStatusCode.Redirect, HttpStatusCode.OK)]
    [InlineData("/Admin/Site/database", HttpStatusCode.Redirect, HttpStatusCode.OK)]
    [InlineData("/Admin/Nothing", HttpStatusCode.NotFound, HttpStatusCode.NotFound)]
    [InlineData("/Admin/Ratings/nothing", HttpStatusCode.NotFound, HttpStatusCode.NotFound)]
    public async Task OnlyTheMaintainerGetsInAndWhatNamesNothingIsNoPage(string address, HttpStatusCode forAnybodyElse, HttpStatusCode forTheMaintainer)
    {
        using var visitor = fixture.NewVisitor();
        await AnswersAsync(forAnybodyElse);
        await visitor.SignInAsync(await fixture.Seed.SeedUserAsync("PLAYERONE"));
        await AnswersAsync(forAnybodyElse);
        await visitor.SignInAsync(_owner.Id);
        await AnswersAsync(forTheMaintainer);

        async Task AnswersAsync(HttpStatusCode expected)
        {
            using var answer = await visitor.GetAsync(address);
            Assert.Equal(expected, answer.StatusCode);
            if (expected == HttpStatusCode.Redirect) Assert.Equal("/", new Uri(new Uri(fixture.BaseUrl), answer.Headers.Location!).AbsolutePath);
        }
    }
}
