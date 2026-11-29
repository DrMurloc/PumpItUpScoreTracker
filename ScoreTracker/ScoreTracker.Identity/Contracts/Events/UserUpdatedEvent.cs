using ScoreTracker.Domain.Models;

namespace ScoreTracker.Identity.Contracts.Events
{
    [ExcludeFromCodeCoverage]
    public sealed record UserUpdatedEvent(Guid UserId, string? Country, bool IsPublic)
    {
        public static UserUpdatedEvent From(User user)
        {
            return new UserUpdatedEvent(user.Id, user.Country, user.IsPublic);
        }
    }
}
