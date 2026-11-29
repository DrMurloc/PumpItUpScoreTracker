using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts
{
    public interface IDiscordFeedReader
    {
        Task<IReadOnlyList<DiscordFeedChannel>> GetSubscribedChannels(string feedKind, MixEnum mix,
            CancellationToken cancellationToken);
    }

    [ExcludeFromCodeCoverage]
    public sealed record DiscordFeedChannel(ulong ChannelId, string? Culture);

    public static class DiscordFeedKinds
    {
        public const string WeeklyCharts = "WeeklyCharts";
        public const string DailyStep = "DailyStep";
        public const string OfficialLeaderboards = "OfficialLeaderboards";
    }
}
