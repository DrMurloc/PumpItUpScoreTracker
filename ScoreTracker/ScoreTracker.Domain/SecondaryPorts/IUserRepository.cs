using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IUserRepository
{
    Task SaveUser(User user, CancellationToken cancellationToken = default);

    Task CreateExternalLogin(Guid userId, string loginProviderName, string externalId,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<ExternalLoginRecord>> GetExternalLogins(Guid userId,
        CancellationToken cancellationToken = default);

    Task RemoveExternalLogin(Guid userId, string loginProviderName, string externalId,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<User>> SearchForUsersByName(string searchText, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<User>> SearchVisibleUsers(string term, int take, IReadOnlyCollection<Guid> alsoVisible,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<User>> GetUsersByGameTag(Name gameTag, CancellationToken cancellationToken = default);
    Task<User?> GetUser(Guid userId, CancellationToken cancellationToken = default);
    Task<DateTimeOffset> GetClaimsInvalidatedAt(Guid userId, CancellationToken cancellationToken = default);

    Task<bool> TrySpendDeepScan(Guid userId, CancellationToken cancellationToken = default);

    Task<int> GetDeepScansRemaining(Guid userId, CancellationToken cancellationToken = default);

    Task ResetDeepScans(int allowance, CancellationToken cancellationToken = default);
    Task<IEnumerable<User>> GetUsers(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default);

    Task<User?> GetUserByExternalLogin(string loginProviderName, string externalId,
        CancellationToken cancellationToken = default);

    Task<IDictionary<string, string>> GetUserUiSettings(Guid userId, CancellationToken cancellationToken = default);

    Task SaveUserUiSetting(Guid userId, string setting, string value, CancellationToken cancellationToken = default);

    Task ClearUserUiSetting(Guid userId, string setting, CancellationToken cancellationToken = default);

    Task<Guid?> GetUserApiToken(Guid userId, CancellationToken cancellationToken = default);
    Task<User?> GetUserByApiToken(Guid apiToken, CancellationToken cancellationToken = default);
    Task<User?> GetUserWhoSignsInWithToken(Guid apiToken, CancellationToken cancellationToken = default);
    Task SetUserApiToken(Guid userId, Guid apiToken, CancellationToken cancellationToken = default);

    Task CreateCountry(CountryRecord country, CancellationToken cancellationToken = default);
    Task<Uri?> GetCountryImage(Name countryName, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<Name, Uri>> GetCountryImages(CancellationToken cancellationToken = default);
    Task<IEnumerable<CountryRecord>> GetCountries(CancellationToken cancellationToken = default);

    Task<PlayerbaseCounts> GetPlayerbaseCounts(CancellationToken cancellationToken = default);
}