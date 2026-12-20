using System;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using ScoreTracker.Data.DevTooling;
using ScoreTracker.Web.Controllers.Api.V2;

namespace ScoreTracker.Tests.Api;

public sealed class DevHarnessRouteTests
{
    private static readonly Type[] V2Controllers =
    {
        typeof(MixesController), typeof(SongsController), typeof(ChartsController),
        typeof(ChartScoresController), typeof(TierListsController), typeof(PlayersController),
        typeof(OfficialController), typeof(WeeklyChartsController), typeof(VersionsController)
    };

    private static string[] RegisteredRoutes()
    {
        return V2Controllers.SelectMany(controller =>
        {
            var prefix = controller.GetCustomAttribute<RouteAttribute>()?.Template;
            return controller.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .SelectMany(m => m.GetCustomAttributes<HttpGetAttribute>())
                .Select(get => Combine(prefix, get.Template));
        }).Distinct().ToArray();
    }

    private static string Combine(string? prefix, string? template)
    {
        if (string.IsNullOrEmpty(template)) return prefix ?? string.Empty;
        if (template.StartsWith('/')) return template.TrimStart('/');

        return string.IsNullOrEmpty(prefix) ? template : $"{prefix}/{template}";
    }

    private static bool Serves(string registered, string requested)
    {
        var left = registered.Split('/');
        var right = requested.Split('/');
        if (left.Length != right.Length) return false;

        return left.Zip(right).All(pair =>
            pair.First.StartsWith('{') || pair.Second.StartsWith('{')
            || string.Equals(pair.First, pair.Second, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void EveryHarnessUrlResolvesToARegisteredRoute()
    {
        var registered = RegisteredRoutes();

        var missing = DevApiReader.RouteTemplates
            .Where(requested => !registered.Any(r => Serves(r, requested)))
            .ToArray();

        Assert.True(missing.Length == 0,
            $"The dev harness requests routes that are not registered: {string.Join(", ", missing)}. " +
            $"Registered: {string.Join(", ", registered.OrderBy(r => r))}");
    }

    [Fact]
    public void AnExtraSegmentIsNotServed()
    {
        Assert.False(Serves("api/v2/chart-scoring-levels", "api/v2/chart-analysis/chart-scoring-levels"));
        Assert.True(Serves("api/v2/tier-lists/{listType}", "api/v2/tier-lists/score-difficulty"));
    }

    [Fact]
    public void TheRouteScanFindsSomething()
    {
        Assert.NotEmpty(RegisteredRoutes());
        Assert.NotEmpty(DevApiReader.RouteTemplates);
    }
}
