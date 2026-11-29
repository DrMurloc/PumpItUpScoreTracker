namespace ScoreTracker.ExplorationTests.DiscordCanary;

public sealed class SessionShowcaseFactAttribute : FactAttribute
{
    public SessionShowcaseFactAttribute()
    {
        if (!ExploreOptIn.Names(ExploreOptIn.Discord))
            Skip = ExploreOptIn.SkipReason("Session showcase (posts to the lab channel)", ExploreOptIn.Discord);
        else if (!RealSessionShowcaseTests.Configured)
            Skip = "Session showcase: configure Discord:BotToken + DiscordTest:CanaryChannelId + " +
                   "DiscordTest:ExampleConnectionString user-secrets (AppHost store) to replay a real " +
                   "session from the local database to the lab channel.";
    }
}
