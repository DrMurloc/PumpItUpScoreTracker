namespace ScoreTracker.ExplorationTests.LiveSite;

public sealed class LiveSiteFactAttribute : FactAttribute
{
    public LiveSiteFactAttribute()
    {
        if (!ExploreOptIn.Names(ExploreOptIn.LiveSite))
            Skip = ExploreOptIn.SkipReason("Live-site test (signs in to the real PIU site)", ExploreOptIn.LiveSite);
        else if (!PiuGameSessionFixture.CredentialsConfigured)
            Skip = "Live-site test: configure PiuTest:Username/PiuTest:Password user-secrets " +
                   "(AppHost store) or PIU_TEST_USERNAME/PIU_TEST_PASSWORD env vars to run against the real PIU site.";
    }
}
