using System.Reflection;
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

public static class VerticalAssemblies
{
    public static Assembly[] All()
    {
        return new[]
        {
            typeof(CatalogRegistrationExtensions).Assembly,
            typeof(ChartCommentsRegistrationExtensions).Assembly,
            typeof(ChartIntelligenceRegistrationExtensions).Assembly,
            typeof(CommunitiesRegistrationExtensions).Assembly,
            typeof(CommunityToolsRegistrationExtensions).Assembly,
            typeof(EventCompetitionRegistrationExtensions).Assembly,
            typeof(HomePageRegistrationExtensions).Assembly,
            typeof(IdentityRegistrationExtensions).Assembly,
            typeof(LeaderboardsRegistrationExtensions).Assembly,
            typeof(OfficialMirrorRegistrationExtensions).Assembly,
            typeof(OperationsRegistrationExtensions).Assembly,
            typeof(PlayerProgressRegistrationExtensions).Assembly,
            typeof(RandomizerRegistrationExtensions).Assembly,
            typeof(RecapsRegistrationExtensions).Assembly,
            typeof(RivalsRegistrationExtensions).Assembly,
            typeof(ScoreLedgerRegistrationExtensions).Assembly,
            typeof(SeasonsRegistrationExtensions).Assembly,
            typeof(TranslationsRegistrationExtensions).Assembly,
            typeof(WeeklyChallengeRegistrationExtensions).Assembly
        };
    }
}
