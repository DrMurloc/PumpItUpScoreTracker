using ScoreTracker.Catalog.Wiring;
using ScoreTracker.ChartComments.Wiring;
using ScoreTracker.ChartIntelligence.Wiring;
using ScoreTracker.Communities.Wiring;
using ScoreTracker.CommunityTools.Wiring;
using ScoreTracker.Data.Persistence;
using ScoreTracker.EventCompetition.Wiring;
using ScoreTracker.HomePage.Wiring;
using ScoreTracker.Identity.Wiring;
using ScoreTracker.Leaderboards.Wiring;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.Operations.Wiring;
using ScoreTracker.PlayerProgress.Wiring;
using ScoreTracker.Randomizer.Wiring;
using ScoreTracker.Recaps.Wiring;
using ScoreTracker.Rivals.Wiring;
using ScoreTracker.ScoreLedger.Wiring;
using ScoreTracker.Seasons.Wiring;
using ScoreTracker.Translations.Wiring;
using ScoreTracker.WeeklyChallenge.Wiring;

namespace ScoreTracker.CompositionRoot;

public static class VerticalModelContributions
{
    public static IDbModelContribution[] All()
    {
        return new IDbModelContribution[]
        {
            new CatalogModelContribution(), new ChartCommentsModelContribution(), new ChartIntelligenceModelContribution(), new CommunitiesModelContribution(), new CommunityToolsModelContribution(), new EventCompetitionModelContribution(), new HomePageModelContribution(), new IdentityModelContribution(), new LeaderboardsModelContribution(), new OfficialMirrorModelContribution(), new OperationsModelContribution(), new PlayerProgressModelContribution(), new RandomizerModelContribution(), new RecapsModelContribution(), new RivalsModelContribution(), new ScoreLedgerModelContribution(), new SeasonsModelContribution(), new TranslationsModelContribution(), new WeeklyChallengeModelContribution()
        };
    }
}
