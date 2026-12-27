using ScoreTracker.Domain.Models;

namespace ScoreTracker.Identity.Contracts.Events
{
    [ExcludeFromCodeCoverage]
    public sealed record UserUpdatedEvent(
        Guid UserId,
        string? Country,
        bool IsPublic,
        string? State = null,
        string? CountryBefore = null,
        string? StateBefore = null)
    {
        public static UserUpdatedEvent From(User user, User? before = null)
        {
            return new UserUpdatedEvent(user.Id, user.Country, user.IsPublic, user.State?.Code, before?.Country,
                before?.State?.Code);
        }
    }
}
