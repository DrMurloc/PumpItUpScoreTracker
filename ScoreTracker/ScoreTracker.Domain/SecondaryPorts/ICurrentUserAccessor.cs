using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface ICurrentUserAccessor
{
    bool IsLoggedIn { get; }
    User User { get; }

    Task SetCurrentUser(User user);

    void SetScopedUser(User user);

    bool IsLoggedInAsAdmin { get; }
}