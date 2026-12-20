using System.Reflection;
using Microsoft.AspNetCore.Components;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class WidgetRenderContractTests
{
    private static readonly (string Name, Type Type)[] Contract =
    {
        ("Widget", typeof(HomePageWidgetRecord)),
        ("EffectiveMix", typeof(MixEnum)),
        ("EditMode", typeof(bool)),
        ("OnChartClick", typeof(EventCallback<ChartClickContext>)),
        ("RefreshToken", typeof(int))
    };

    [Fact]
    public void EveryRegisteredWidgetDeclaresTheRenderContract()
    {
        foreach (var descriptor in WidgetRegistry.All)
        {
            var parameters = descriptor.RenderComponent
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetCustomAttribute<ParameterAttribute>() != null)
                .ToDictionary(p => p.Name, p => p.PropertyType);

            foreach (var (name, type) in Contract)
            {
                Assert.True(parameters.TryGetValue(name, out var actual),
                    $"{descriptor.RenderComponent.Name} ({descriptor.TypeId}) is missing [Parameter] {name} — " +
                    "DynamicComponent would throw at render.");
                Assert.True(actual == type,
                    $"{descriptor.RenderComponent.Name} ({descriptor.TypeId}).{name} is {actual}, expected {type}.");
            }
        }
    }
}
