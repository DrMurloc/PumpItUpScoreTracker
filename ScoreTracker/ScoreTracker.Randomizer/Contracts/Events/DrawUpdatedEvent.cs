using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Events
{
    [ExcludeFromCodeCoverage]
    public sealed record DrawUpdatedEvent(Guid DrawId, Guid Slug, Guid? TournamentId = null) : INotification
    {
    }
}
