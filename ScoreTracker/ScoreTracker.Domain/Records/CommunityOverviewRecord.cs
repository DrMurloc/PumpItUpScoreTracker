using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records
{
    [ExcludeFromCodeCoverage]
    public sealed record CommunityOverviewRecord(Name CommunityName, CommunityPrivacyType PrivacyType, int MemberCount,
        bool IsRegional, Guid CommunityId)
    {
        public Place? Place => Places.Of(CommunityName, IsRegional);

        public bool IsBigRegionOrState => Place is { IsCountry: false };
    }
}
