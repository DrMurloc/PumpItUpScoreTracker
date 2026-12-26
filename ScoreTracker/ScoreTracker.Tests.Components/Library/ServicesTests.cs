using System.Reflection;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ServicesTests
{
    private static readonly Type[] MayAskFor = [typeof(IStringLocalizer), typeof(ILogger<>), typeof(Toasts), typeof(NavigationManager)];

    [Theory]
    [Trait("Verifies", "STORY-008")]
    [InlineData(typeof(LibraryFiles))]
    [InlineData(typeof(Stories))]
    public void AComponentAsksOnlyForTheServicesOnTheList(Type inAssembly)
    {
        Problems.None(inAssembly.Assembly.GetTypes().Where(typeof(IComponent).IsAssignableFrom)
            .SelectMany(component => AsksFor(component).Where(service => !MayAskFor.Contains(service.IsGenericType ? service.GetGenericTypeDefinition() : service))
                .Select(service => $"{component.Name} asks for {service.Name}: the page hands a component what it shows")));
    }

    [Theory]
    [InlineData(typeof(ByProperty), typeof(IMediator))]
    [InlineData(typeof(ByConstructor), typeof(IConfiguration))]
    [InlineData(typeof(ByWhatItIsMadeFrom), typeof(IServiceScopeFactory))]
    public void HoweverAComponentAsksItIsSeen(Type component, Type service)
    {
        Assert.Equal([service], AsksFor(component));
    }

    private static IEnumerable<Type> AsksFor(Type component)
    {
        const BindingFlags own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var byProperty = MadeFrom(component).SelectMany(t => t.GetProperties(own))
            .Where(p => p.IsDefined(typeof(InjectAttribute))).Select(p => p.PropertyType);
        return byProperty.Concat(component.GetConstructors(own).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType));
    }

    private static IEnumerable<Type> MadeFrom(Type? type)
    {
        for (; type != null; type = type.BaseType) yield return type;
    }

    private sealed class ByProperty : ComponentBase
    {
        [Inject]
        private IMediator Mediator { get; set; } = null!;
    }

    private sealed class ByConstructor : ComponentBase
    {
        public ByConstructor(IConfiguration configuration)
        {
            _ = configuration;
        }
    }

    private sealed class ByWhatItIsMadeFrom : OwningComponentBase;
}
