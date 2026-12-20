using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetSharedSettingsQuery(Guid ShareToken) : IQuery<SavedRandomizerSettings?>
    {
    }
}
