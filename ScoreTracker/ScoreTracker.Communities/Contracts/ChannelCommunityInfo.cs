using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts
{
    [ExcludeFromCodeCoverage]
    public sealed record ChannelCommunityInfo(Name Name, bool IsRegional, string? Culture = null);
}
