using ScoreTracker.Domain.Records;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetOfficialUcsEntryQuery(int PiuGameId) : IQuery<PiuGameUcsEntry?>
{
}
