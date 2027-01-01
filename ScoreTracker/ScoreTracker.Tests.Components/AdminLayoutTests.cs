using System;
using System.Linq;
using System.Reflection;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Domain.Models;
using ScoreTracker.Web.Pages.Admin;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class AdminLayoutTests : ComponentTestBase
{
    private static readonly RenderFragment AdminPage =
        builder => builder.AddMarkupContent(0, "<p id=\"admin-page\">admin</p>");

    public AdminLayoutTests()
    {
        Services.AddScoped<ShellContext>().AddSingleton<IUiNotificationHub, UiNotificationHub>().AddSingleton<AdminNews>();
    }

    [Fact]
    public void ANonAdminGetsNothingOfTheAdminPageAndIsSentHome()
    {
        CurrentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(false);
        var navigation = Services.GetRequiredService<FakeNavigationManager>();
        navigation.NavigateTo("/Admin");

        var layout = RenderComponent<AdminLayout>(p => p.Add(l => l.Body, AdminPage));

        Assert.Empty(layout.FindAll("#admin-page"));
        Assert.Equal("/", new Uri(navigation.Uri).AbsolutePath);
    }

    [Theory]
    [Trait("Verifies", "NAV-017")]
    [Trait("Verifies", "REVIEW-001")]
    [InlineData(FeatureState.Dark, "/Admin/CommunityTools", false)]
    [InlineData(FeatureState.SemiDark, "/Admin/CommunityTools", false)]
    [InlineData(FeatureState.Live, "/Admin/CommunityTools", true)]
    [InlineData(FeatureState.Live, "/admin/communitytools/?from=1", true)]
    [InlineData(FeatureState.Live, "/Admin/Toggles", false)]
    [InlineData(FeatureState.Live, "/Admin", false)]
    [InlineData(FeatureState.Live, "/Admin/Ratings", false)]
    [InlineData(FeatureState.Live, "/Admin/Ratings/rollup-season-stats", false)]
    [InlineData(FeatureState.Live, "/Admin/Nothing", true)]
    [InlineData(FeatureState.Live, "/Admin/Ratings/nothing", true)]
    public void OnceTheNewToolReviewIsThereAnybodyElseIsToldThereIsNoSuchPage(FeatureState state, string address, bool isNotFound)
    {
        CurrentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(false);
        Toggles.Set(FeatureToggle.CommunityToolsPages, state);
        var navigation = Services.GetRequiredService<FakeNavigationManager>();
        navigation.NavigateTo(address);
        var wasNotFound = false;
        navigation.OnNotFound += (_, _) => wasNotFound = true;

        var layout = RenderComponent<AdminLayout>(p => p.Add(l => l.Body, AdminPage));

        Assert.Empty(layout.FindAll("#admin-page"));
        Assert.Equal((isNotFound, isNotFound ? new Uri(new Uri(navigation.BaseUri), address).AbsolutePath : "/"), (wasNotFound, new Uri(navigation.Uri).AbsolutePath));
    }

    [Theory]
    [Trait("Verifies", "ADMIN-002")]
    [Trait("Verifies", "ADMIN-022")]
    [InlineData("/Admin", true, "")]
    [InlineData("/Admin/Ratings", true, "")]
    [InlineData("/admin/tierlists/process-pass-tier-list", true, "")]
    [InlineData("/Admin/Translations", true, "/Admin /Admin/Players")]
    [InlineData("/Admin/BulkAddCharts", true, "/Admin /Admin/Charts")]
    [InlineData("/Admin/Nothing", false, "")]
    [InlineData("/Admin/Charts/process-pass-tier-list", false, "")]
    public void AnAdminGetsEveryAdminPageWithTheWayBackOverThoseBehindAPart(string address, bool isThere, string way)
    {
        CurrentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(true);
        var navigation = Services.GetRequiredService<FakeNavigationManager>();
        navigation.NavigateTo(address);
        var wasNotFound = false;
        navigation.OnNotFound += (_, _) => wasNotFound = true;

        var layout = RenderComponent<AdminLayout>(p => p.Add(l => l.Body, AdminPage));

        Assert.Equal((isThere ? 1 : 0, !isThere), (layout.FindAll("#admin-page").Count, wasNotFound));
        Assert.Equal(way, string.Join(' ', layout.FindAll(".ad-way a").Select(link => link.GetAttribute("href"))));
    }

    [Fact]
    public void EveryAdminPageRendersInsideTheAdminLayout()
    {
        var pages = typeof(AdminLayout).Assembly.GetTypes()
            .Where(t => t.GetCustomAttributes<RouteAttribute>().Any(r => IsAdminRoute(r.Template)))
            .ToArray();

        Assert.NotEmpty(pages);
        Assert.All(pages,
            page => Assert.Equal(typeof(AdminLayout), page.GetCustomAttribute<LayoutAttribute>()?.LayoutType));
    }

    private static bool IsAdminRoute(string template)
    {
        return template.Equals("/Admin", StringComparison.OrdinalIgnoreCase)
               || template.StartsWith("/Admin/", StringComparison.OrdinalIgnoreCase);
    }
}
