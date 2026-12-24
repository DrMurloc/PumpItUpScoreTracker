using ScoreTracker.Catalog.Wiring;
using ScoreTracker.ChartIntelligence.Wiring;
using ScoreTracker.Communities.Wiring;
using ScoreTracker.CommunityTools.Wiring;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Persistence;
using ScoreTracker.EventCompetition.Wiring;
using ScoreTracker.HomePage.Wiring;
using ScoreTracker.Identity.Wiring;
using ScoreTracker.Leaderboards.Wiring;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.PlayerProgress.Wiring;
using ScoreTracker.Randomizer.Wiring;
using ScoreTracker.Recaps.Wiring;
using ScoreTracker.ScoreLedger.Wiring;
using ScoreTracker.WeeklyChallenge.Wiring;
using Xunit;

namespace ScoreTracker.Tests.Integration;

public sealed class ModelContributionRegistrationTests
{
    [Fact]
    public void EveryModelContributionIsRegistered()
    {
        var assemblies = new[]
        {
            typeof(ScoreLedgerModelContribution).Assembly,
            typeof(PlayerProgressModelContribution).Assembly,
            typeof(ChartIntelligenceModelContribution).Assembly,
            typeof(WeeklyChallengeModelContribution).Assembly,
            typeof(EventCompetitionModelContribution).Assembly,
            typeof(CommunitiesModelContribution).Assembly,
            typeof(CommunityToolsModelContribution).Assembly,
            typeof(RandomizerModelContribution).Assembly,
            typeof(HomePageModelContribution).Assembly,
            typeof(IdentityModelContribution).Assembly,
            typeof(LeaderboardsModelContribution).Assembly,
            typeof(RecapsModelContribution).Assembly,
            typeof(CatalogModelContribution).Assembly,
            typeof(OfficialMirrorModelContribution).Assembly
        }.Distinct();

        var registered = VerticalModelContributions.All().Select(c => c.GetType()).ToHashSet();
        var missing = assemblies.SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false })
            .Where(t => typeof(IDbModelContribution).IsAssignableFrom(t))
            .Where(t => !registered.Contains(t))
            .Select(t => t.FullName!)
            .ToArray();

        Assert.True(missing.Length == 0,
            "These model contributions are not listed in VerticalModelContributions.All(), so " +
            "their tables drop out of every scaffolded migration and out of any environment " +
            $"built from scratch: {string.Join(", ", missing)}");
    }
}
