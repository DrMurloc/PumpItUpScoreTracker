namespace ScoreTracker.ExplorationTests.DiscordCanary;

public sealed class DiscordCanaryFactAttribute : FactAttribute
{
    public DiscordCanaryFactAttribute()
    {
        if (!ExploreOptIn.Names(ExploreOptIn.Discord))
            Skip = ExploreOptIn.SkipReason("Discord canary (posts to the lab channel)", ExploreOptIn.Discord);
        else if (!DiscordCanaryTests.Configured)
            Skip = "Discord canary: configure Discord:BotToken + DiscordTest:CanaryChannelId user-secrets " +
                   "(AppHost store) or DISCORD_CANARY_TOKEN/DISCORD_CANARY_CHANNEL env vars to post to the lab channel.";
    }
}
