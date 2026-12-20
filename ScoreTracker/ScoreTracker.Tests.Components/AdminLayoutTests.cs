using System;
using System.Linq;
using System.Reflection;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Web.Pages.Admin;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class AdminLayoutTests : ComponentTestBase
{
    private static readonly RenderFragment AdminPage =
        builder => builder.AddMarkupContent(0, "<p id=\"admin-page\">admin</p>");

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

    [Fact]
    public void AnAdminGetsTheAdminPage()
    {
        CurrentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(true);

        var layout = RenderComponent<AdminLayout>(p => p.Add(l => l.Body, AdminPage));

        Assert.Single(layout.FindAll("#admin-page"));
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
