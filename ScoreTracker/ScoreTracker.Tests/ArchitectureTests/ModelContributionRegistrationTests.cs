using System;
using System.Linq;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Persistence;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Every vertical's tables are in <see cref="VerticalModelContributions" />. A contribution that is missing there
///     gives no error: the DbContext simply doesn't know its tables, so the next scaffolded migration drops them, and
///     a database built from scratch never has them. The verticals come from <see cref="ReferencedVerticals" />, so
///     a new one is looked at without anybody adding it here.
/// </summary>
public sealed class ModelContributionRegistrationTests
{
    [Fact]
    public void EveryModelContributionIsRegistered()
    {
        var registered = VerticalModelContributions.All().Select(c => c.GetType()).ToHashSet();
        var contributions = ReferencedVerticals.All().SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false })
            .Where(t => typeof(IDbModelContribution).IsAssignableFrom(t))
            .ToArray();
        var missing = contributions.Where(t => !registered.Contains(t)).Select(t => t.FullName!).ToArray();

        Assert.True(contributions.Length >= 10, $"Only found {contributions.Length} model contributions.");
        Assert.True(missing.Length == 0,
            "These model contributions are not listed in VerticalModelContributions.All(), so " +
            "their tables drop out of every scaffolded migration and out of any environment " +
            $"built from scratch: {string.Join(", ", missing)}");
    }
}
