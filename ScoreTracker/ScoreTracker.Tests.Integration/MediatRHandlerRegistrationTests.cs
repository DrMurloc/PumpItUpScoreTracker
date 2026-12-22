using System;
using System.Linq;
using System.Reflection;
using MassTransit;
using MediatR;
using ScoreTracker.CompositionRoot;
using Xunit;

namespace ScoreTracker.Tests.Integration;

public sealed class MediatRHandlerRegistrationTests
{
    private static readonly Type[] HandlerInterfaces =
    {
        typeof(IRequestHandler<>), typeof(IRequestHandler<,>), typeof(INotificationHandler<>)
    };

    private static bool IsHandler(Type type)
    {
        return type is { IsClass: true, IsAbstract: false }
               && type.GetInterfaces().Any(i => i.IsGenericType
                                                && HandlerInterfaces.Contains(i.GetGenericTypeDefinition()));
    }

    private static bool IsConsumer(Type type)
    {
        return type is { IsClass: true, IsAbstract: false }
               && type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IConsumer<>));
    }

    private static Assembly[] VerticalAssembliesInSolution()
    {
        var root = typeof(VerticalModelContributions).Assembly;
        return root.GetReferencedAssemblies()
            .Where(name => name.Name is not null
                           && name.Name.StartsWith("ScoreTracker.", StringComparison.Ordinal))
            .Select(Assembly.Load)
            .Where(a => a.GetTypes().Any(t => t.Namespace?.EndsWith(".Wiring", StringComparison.Ordinal) == true))
            .ToArray();
    }

    [Fact]
    public void EveryVerticalWithHandlersIsInTheHostsScan()
    {
        var scanned = VerticalAssemblies.All().ToHashSet();

        var missing = VerticalAssembliesInSolution()
            .Where(a => a.GetTypes().Any(IsHandler))
            .Where(a => !scanned.Contains(a))
            .Select(a => a.GetName().Name)
            .ToArray();

        Assert.True(missing.Length == 0,
            "These assemblies define MediatR handlers but are not in VerticalAssemblies.All(), so " +
            $"every one of their handlers is unregistered at runtime: {string.Join(", ", missing)}");
    }

    [Fact]
    public void TheScanFindsTheVerticalsAndTheirHandlers()
    {
        var verticals = VerticalAssembliesInSolution();

        Assert.True(verticals.Length >= 10, $"Only found {verticals.Length} vertical assemblies.");
        Assert.Contains(verticals, a => a.GetName().Name == "ScoreTracker.CommunityTools");
        Assert.Contains(verticals, a => a.GetTypes().Any(IsHandler));
    }

    [Fact]
    public void TheScanListCarriesNoDeadEntries()
    {
        var dead = VerticalAssemblies.All()
            .Where(a => !a.GetTypes().Any(t => IsHandler(t) || IsConsumer(t)))
            .Select(a => a.GetName().Name)
            .ToArray();

        Assert.True(dead.Length == 0,
            "VerticalAssemblies.All() names assemblies that answer no request and listen to no message: " +
            string.Join(", ", dead));
    }
}
