using System;
using System.Linq;
using MassTransit;
using MediatR;
using ScoreTracker.CompositionRoot;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     The host scans <see cref="VerticalAssemblies" /> for MediatR handlers, and nothing else registers them. A
///     vertical that is missing there builds, starts and draws its pages, and every request to it throws "no service
///     for IRequestHandler" the first time somebody uses it. Component tests mock <c>IMediator</c>, so they don't see
///     it. The verticals to compare with come from <see cref="ReferencedVerticals" />.
/// </summary>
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

    [Fact]
    public void EveryVerticalWithHandlersIsInTheHostsScan()
    {
        var scanned = VerticalAssemblies.All().ToHashSet();

        var missing = ReferencedVerticals.All()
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
        var verticals = ReferencedVerticals.All();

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
