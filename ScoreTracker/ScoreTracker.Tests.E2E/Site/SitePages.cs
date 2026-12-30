using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Razor.Hosting;
using ScoreTracker.Domain.Models;
using ScoreTracker.Web;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Tests.E2E.Site;

internal static class SitePages
{
    private const string RouteOfARazorPage = "RouteTemplate";

    private static readonly Dictionary<string, FeatureToggle?> Found = Components().Concat(RazorPages()).ToDictionary(page => page.Address, page => page.Hidden);

    public static IEnumerable<string> All => Found.Keys.Order(StringComparer.Ordinal);

    public static bool IsHidden(string page) => Found.GetValueOrDefault(page) != null;

    private static IEnumerable<(string Address, FeatureToggle? Hidden)> Components()
    {
        return from type in typeof(App).Assembly.GetTypes()
            from route in type.GetCustomAttributes<RouteAttribute>()
            where typeof(IComponent).IsAssignableFrom(type)
            select (route.Template, type.GetCustomAttribute<BehindToggleAttribute>()?.Toggle);
    }

    private static IEnumerable<(string Address, FeatureToggle? Hidden)> RazorPages()
    {
        return from view in typeof(App).Assembly.GetCustomAttributes<RazorCompiledItemAttribute>()
            from about in view.Type.GetCustomAttributes<RazorCompiledItemMetadataAttribute>()
            where about.Key == RouteOfARazorPage
            select ($"/{about.Value.TrimStart('/')}", (FeatureToggle?)null);
    }
}
