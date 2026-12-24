using MassTransit;
using ScoreTracker.Catalog.Wiring;
using ScoreTracker.ChartComments.Wiring;
using ScoreTracker.ChartIntelligence.Wiring;
using ScoreTracker.Communities.Wiring;
using ScoreTracker.CommunityTools.Wiring;
using ScoreTracker.EventCompetition.Wiring;
using ScoreTracker.HomePage.Wiring;
using ScoreTracker.Identity.Wiring;
using ScoreTracker.Leaderboards.Wiring;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.PlayerProgress.Wiring;
using ScoreTracker.Randomizer.Wiring;
using ScoreTracker.Recaps.Wiring;
using ScoreTracker.Rivals.Wiring;
using ScoreTracker.ScoreLedger.Wiring;
using ScoreTracker.Seasons.Wiring;
using ScoreTracker.Translations.Wiring;
using ScoreTracker.WeeklyChallenge.Wiring;

namespace ScoreTracker.CompositionRoot;

public static class VerticalConsumers
{
    public static void AddAll(IRegistrationConfigurator configurator)
    {
        configurator.AddPlayerProgressConsumers();
        configurator.AddScoreLedgerConsumers();
        configurator.AddOfficialMirrorConsumers();
        configurator.AddChartIntelligenceConsumers();
        configurator.AddWeeklyChallengeConsumers();
        configurator.AddCommunityToolsConsumers();
        configurator.AddChartCommentsConsumers();
        configurator.AddTranslationsConsumers();
        configurator.AddEventCompetitionConsumers();
        configurator.AddCommunitiesConsumers();
        configurator.AddCatalogConsumers();
        configurator.AddIdentityConsumers();
        configurator.AddRandomizerConsumers();
        configurator.AddHomePageConsumers();
        configurator.AddRivalsConsumers();
        configurator.AddSeasonsConsumers();
        configurator.AddLeaderboardsConsumers();
        configurator.AddRecapsConsumers();
    }
}
