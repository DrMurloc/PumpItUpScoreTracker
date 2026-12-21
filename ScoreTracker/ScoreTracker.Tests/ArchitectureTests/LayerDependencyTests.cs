using System;
using System.Linq;
using System.Reflection;
using ScoreTracker.CompositionRoot;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Architecture ratchets (docs/ARCHITECTURE.md): each rule pins a boundary that is already true.
///     Rules are only ever added, never removed â a failure here means a layer boundary
///     regressed, not that the test needs updating.
/// </summary>
public sealed class LayerDependencyTests
{
    private static readonly Assembly DomainAssembly = typeof(Domain.Models.User).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(Application.Commands.SaveChartToListCommand).Assembly;
    private static readonly Assembly SharedKernelAssembly = typeof(SharedKernel.ValueTypes.Name).Assembly;

    private static string[] ReferencedNames(Assembly assembly)
    {
        return assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty).ToArray();
    }

    [Fact]
    public void SharedKernelReferencesNothingButMediatR()
    {
        var unexpected = ReferencedNames(SharedKernelAssembly)
            .Where(n => !n.StartsWith("System", StringComparison.Ordinal)
                        && n != "netstandard" && n != "mscorlib"
                        && n != "MediatR" && n != "MediatR.Contracts")
            .ToArray();

        Assert.True(unexpected.Length == 0,
            $"ScoreTracker.SharedKernel must stay dependency-free (MediatR carve-out only), found: {string.Join(", ", unexpected)}");
    }

    [Fact]
    public void DomainReferencesOnlyItsAllowlistedPackages()
    {
        var allowed = new[]
        {
            "MediatR", "MediatR.Contracts", "Microsoft.Extensions.Logging.Abstractions",
            "ScoreTracker.SharedKernel"
        };
        var unexpected = ReferencedNames(DomainAssembly)
            .Where(n => !n.StartsWith("System", StringComparison.Ordinal)
                        && n != "netstandard" && n != "mscorlib"
                        && !allowed.Contains(n))
            .ToArray();

        Assert.True(unexpected.Length == 0,
            $"ScoreTracker.Domain gained dependencies outside its allowlist: {string.Join(", ", unexpected)}");
    }

    [Fact]
    public void DomainReferencesNoProjectExceptSharedKernel()
    {
        var projectRefs = ReferencedNames(DomainAssembly)
            .Where(n => n.StartsWith("ScoreTracker", StringComparison.Ordinal)
                        && n != "ScoreTracker.SharedKernel")
            .ToArray();

        Assert.True(projectRefs.Length == 0,
            $"ScoreTracker.Domain may reference only SharedKernel, found: {string.Join(", ", projectRefs)}");
    }

    [Fact]
    public void OnlyLedgerInternalTypesInjectThePhoenixRecordRepository()
    {
        var ledger = typeof(ScoreLedger.Wiring.ScoreLedgerRegistrationExtensions).Assembly;
        var violations = VerticalAssemblies.All().Where(a => a != ledger).Prepend(ApplicationAssembly)
            .SelectMany(a => a.GetTypes())
            .Where(t => !t.IsInterface && Injects(t, "IPhoenixRecordRepository"))
            .Select(t => t.FullName)
            .ToArray();

        Assert.True(violations.Length == 0,
            $"Read scores through IScoreReader, not IPhoenixRecordRepository: {string.Join(", ", violations)}");
    }

    [Fact]
    public void OnlyIdentityInjectsTheUserRepository()
    {
        var identity = typeof(Identity.Wiring.IdentityRegistrationExtensions).Assembly;
        var verticalAssemblies = VerticalAssemblies.All().Where(a => a != identity);
        var violations = verticalAssemblies.SelectMany(a => a.GetTypes())
            .Where(t => !t.IsInterface)
            .Where(t => t.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Any(c => c.GetParameters().Any(p => p.ParameterType.Name == "IUserRepository")))
            .Select(t => t.FullName)
            .ToArray();

        Assert.True(violations.Length == 0,
            $"Read users through IUserReader (or send Identity commands), not IUserRepository: {string.Join(", ", violations)}");
    }

    [Fact]
    public void OnlyProgressionInternalTypesInjectThePlayerStatsRepository()
    {
        var allowed = new[] { "PlayerRatingSaga", "WipeUserScoresHandler" };
        var injectors = VerticalAssemblies.All().Prepend(ApplicationAssembly)
            .SelectMany(a => a.GetTypes())
            .Where(t => !t.IsInterface && Injects(t, "IPlayerStatsRepository"))
            .ToArray();
        var violations = injectors.Where(t => !allowed.Contains(t.Name)).Select(t => t.FullName).ToArray();

        Assert.True(violations.Length == 0,
            $"Read player stats through IPlayerStatsReader, not IPlayerStatsRepository: {string.Join(", ", violations)}");

        var stale = allowed.Where(n => injectors.All(t => t.Name != n)).ToArray();
        Assert.True(stale.Length == 0,
            $"These allowlist entries no longer inject IPlayerStatsRepository; remove them: {string.Join(", ", stale)}");
    }

    private static bool Injects(Type type, string portName)
    {
        return type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Any(c => c.GetParameters().Any(p => p.ParameterType.Name == portName));
    }

    [Fact]
    public void ApplicationReferencesNoInfrastructureOrPresentationPackages()
    {
        var forbiddenPrefixes = new[]
        {
            "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Azure", "Discord",
            "SendGrid", "HtmlAgilityPack", "Hangfire", "MudBlazor", "Swashbuckle"
        };
        var references = ReferencedNames(ApplicationAssembly);
        var violations = references
            .Where(n => forbiddenPrefixes.Any(p => n.StartsWith(p, StringComparison.Ordinal)))
            .Concat(references.Where(n => n == "MassTransit"))
            .ToArray();

        Assert.True(violations.Length == 0,
            $"ScoreTracker.Application gained infrastructure/presentation dependencies: {string.Join(", ", violations)}");
    }
}
