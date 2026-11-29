using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Communities.Contracts
{
    [ExcludeFromCodeCoverage]
    public sealed record DiscordFeedSubscriptionRecord(ulong ChannelId, DiscordFeedKind Kind, MixEnum Mix,
        string? Culture = null);
}
