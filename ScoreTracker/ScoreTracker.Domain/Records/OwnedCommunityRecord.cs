using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record OwnedCommunityRecord(Name CommunityName, int MemberCount, int AdminCount);
