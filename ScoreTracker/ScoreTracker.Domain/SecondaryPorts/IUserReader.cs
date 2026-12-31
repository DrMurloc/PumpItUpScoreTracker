using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IUserReader
{
    Task<User?> GetUser(Guid userId, CancellationToken cancellationToken = default);
    Task<IEnumerable<User>> GetUsers(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<User>> GetUsersAndPublicOnesFrom(Name country, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetPublicUserIds(IReadOnlyCollection<Guid> among, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetPublicUserIdsFrom(Name country, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<User>> GetPublicUsersWithGameTag(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<User>> GetUsersByGameTags(IReadOnlyCollection<string> gameTags,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, string>> GetExternalLogins(IEnumerable<Guid> userIds,
        string loginProviderName, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, string>> GetUiSetting(string setting, IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);
}
