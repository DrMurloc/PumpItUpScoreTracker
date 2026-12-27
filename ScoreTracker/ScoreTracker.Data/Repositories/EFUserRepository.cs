using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Data.Repositories;

public sealed class EFUserRepository : IUserRepository, IUserReader
{
    private const int SlicesOfSettings = 16;

    private readonly IMemoryCache _cache;
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFUserRepository(IDbContextFactory<ChartAttemptDbContext> factory,
        IMemoryCache cache)
    {
        _factory = factory;
        _cache = cache;
    }

    public async Task SaveUser(User user, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var existingUser = await database.User.FirstOrDefaultAsync(u => u.Id == user.Id, cancellationToken);
        if (existingUser == null)
        {
            await database.User.AddAsync(new UserEntity
            {
                Name = user.Name,
                Id = user.Id,
                IsPublic = user.IsPublic,
                GameTag = user.GameTag,
                ProfileImage = user.ProfileImage.ToString(),
                CountryName = user.Country,
                IsContentLocked = user.IsContentLocked,
                ClaimsInvalidatedAt = user.ClaimsInvalidatedAt,
                ImportedProfileImage = user.ImportedProfileImage?.ToString(),
                AvatarIsPinned = user.AvatarIsPinned
            }, cancellationToken);
        }
        else
        {
            existingUser.Name = user.Name;
            existingUser.IsPublic = user.IsPublic;
            existingUser.GameTag = user.GameTag;
            existingUser.CountryName = user.Country;
            existingUser.ProfileImage = user.ProfileImage.ToString();
            existingUser.IsContentLocked = user.IsContentLocked;
            existingUser.ClaimsInvalidatedAt = user.ClaimsInvalidatedAt;
            existingUser.ImportedProfileImage = user.ImportedProfileImage?.ToString();
            existingUser.AvatarIsPinned = user.AvatarIsPinned;
        }

        await database.SaveChangesAsync(cancellationToken);
        _cache.Remove(ClaimsInvalidatedAtCacheKey(user.Id));
    }

    private const string PlayerbaseCountsCacheKey = $"{nameof(EFUserRepository)}_PlayerbaseCounts";

    public async Task<PlayerbaseCounts> GetPlayerbaseCounts(CancellationToken cancellationToken = default)
    {
        return (await _cache.GetOrCreateAsync(PlayerbaseCountsCacheKey, async cache =>
        {
            cache.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6);
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            return new PlayerbaseCounts(
                await database.User.LongCountAsync(cancellationToken),
                await database.User.Where(u => u.CountryName != null)
                    .Select(u => u.CountryName)
                    .Distinct()
                    .CountAsync(cancellationToken));
        }))!;
    }

    private static string ClaimsInvalidatedAtCacheKey(Guid userId) =>
        $"{nameof(EFUserRepository)}_ClaimsInvalidatedAt_{userId}";

    public async Task<bool> TrySpendDeepScan(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var spent = await database.User
            .Where(u => u.Id == userId && u.DeepScansRemaining > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.DeepScansRemaining, u => u.DeepScansRemaining - 1),
                cancellationToken);
        return spent > 0;
    }

    public async Task<int> GetDeepScansRemaining(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.User.Where(u => u.Id == userId)
            .Select(u => u.DeepScansRemaining)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task ResetDeepScans(int allowance, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.User
            .Where(u => u.DeepScansRemaining != allowance)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.DeepScansRemaining, allowance), cancellationToken);
    }

    public async Task<DateTimeOffset> GetClaimsInvalidatedAt(Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _cache.GetOrCreateAsync(ClaimsInvalidatedAtCacheKey(userId), async cache =>
        {
            cache.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            return await database.User.Where(u => u.Id == userId)
                .Select(u => (DateTimeOffset?)u.ClaimsInvalidatedAt)
                .SingleOrDefaultAsync(cancellationToken) ?? DateTimeOffset.MinValue;
        });
    }

    public async Task CreateExternalLogin(Guid userId, string loginProviderName, string externalId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entity = new ExternalLoginEntity
        {
            ExternalId = externalId,
            LoginProvider = loginProviderName,
            UserId = userId
        };
        await database.ExternalLogin.AddAsync(entity, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<ExternalLoginRecord>> GetExternalLogins(Guid userId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.ExternalLogin.Where(e => e.UserId == userId)
            .OrderBy(e => e.LoginProvider)
            .Select(e => new ExternalLoginRecord(e.LoginProvider, e.ExternalId))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetExternalLogins(IEnumerable<Guid> userIds,
        string loginProviderName, CancellationToken cancellationToken = default)
    {
        var ids = userIds as IReadOnlyCollection<Guid> ?? userIds.ToArray();
        if (ids.Count == 0) return new Dictionary<Guid, string>();

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var rows = await database.ExternalLogin
            .Where(e => e.LoginProvider == loginProviderName && ids.Contains(e.UserId))
            .Select(e => new { e.UserId, e.ExternalId })
            .ToArrayAsync(cancellationToken);

        return rows.GroupBy(r => r.UserId)
            .ToDictionary(g => g.Key, g => g.First().ExternalId);
    }

    public async Task RemoveExternalLogin(Guid userId, string loginProviderName, string externalId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entity = await database.ExternalLogin.SingleOrDefaultAsync(
            e => e.UserId == userId && e.LoginProvider == loginProviderName && e.ExternalId == externalId,
            cancellationToken);
        if (entity == null) return;

        database.ExternalLogin.Remove(entity);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<User>> SearchForUsersByName(string searchText,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.User.Where(u => u.Name.Contains(searchText))
            .OrderBy(u => u.Name)
            .Select(u => new User(u.Id, u.Name, u.IsPublic, u.GameTag, new Uri(u.ProfileImage), u.CountryName,
                u.IsContentLocked, u.ClaimsInvalidatedAt,
                u.ImportedProfileImage == null ? null : new Uri(u.ImportedProfileImage), u.AvatarIsPinned))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<User>> SearchVisibleUsers(string term, int take,
        IReadOnlyCollection<Guid> alsoVisible, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(term) || take <= 0) return Array.Empty<User>();

        var visible = alsoVisible.ToArray();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var visibleUsers = database.User.Where(u => u.IsPublic || visible.Contains(u.Id));
        var matched = term.Any(char.IsSurrogate)
            ? SupplementaryMatches(visibleUsers, term)
            : visibleUsers
                .Where(u => u.Name.Contains(term) || (u.GameTag != null && u.GameTag.Contains(term)))
                .OrderBy(u => u.Name == term ? 0
                    : u.GameTag == term ? 1
                    : u.Name.StartsWith(term) ? 2
                    : u.GameTag != null && u.GameTag.StartsWith(term) ? 3
                    : 4);
        return await matched
            .ThenBy(u => u.Name)
            .Take(take)
            .Select(u => new User(u.Id, u.Name, u.IsPublic, u.GameTag, new Uri(u.ProfileImage), u.CountryName,
                u.IsContentLocked, u.ClaimsInvalidatedAt,
                u.ImportedProfileImage == null ? null : new Uri(u.ImportedProfileImage), u.AvatarIsPinned))
            .ToArrayAsync(cancellationToken);
    }

    private const string SupplementaryCollation = "Latin1_General_100_CI_AS_SC";

    private static IOrderedQueryable<UserEntity> SupplementaryMatches(IQueryable<UserEntity> users, string term)
    {
        return users
            .Where(u => EF.Functions.Collate(u.Name, SupplementaryCollation).Contains(term)
                        || (u.GameTag != null && EF.Functions.Collate(u.GameTag, SupplementaryCollation).Contains(term)))
            .OrderBy(u => EF.Functions.Collate(u.Name, SupplementaryCollation) == term ? 0
                : u.GameTag != null && EF.Functions.Collate(u.GameTag, SupplementaryCollation) == term ? 1
                : EF.Functions.Collate(u.Name, SupplementaryCollation).StartsWith(term) ? 2
                : u.GameTag != null && EF.Functions.Collate(u.GameTag, SupplementaryCollation).StartsWith(term) ? 3
                : 4);
    }

    public async Task<IEnumerable<User>> GetUsersByGameTag(Name gameTag,
        CancellationToken cancellationToken = default)
    {
        string tag = gameTag;
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.User.Where(u => u.GameTag == tag)
            .Select(u => new User(u.Id, u.Name, u.IsPublic, u.GameTag, new Uri(u.ProfileImage), u.CountryName,
                u.IsContentLocked, u.ClaimsInvalidatedAt,
                u.ImportedProfileImage == null ? null : new Uri(u.ImportedProfileImage), u.AvatarIsPinned))
            .ToArrayAsync(cancellationToken);
    }


    public async Task<IReadOnlyList<User>> GetUsersAndPublicOnesFrom(Name country, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
    {
        string name = country;
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.User.Where(u => EF.Parameter(userIds).Contains(u.Id))
            .Union(database.User.Where(u => u.IsPublic && u.CountryName == name))
            .Select(u => new User(u.Id, u.Name, u.IsPublic, u.GameTag, new Uri(u.ProfileImage), u.CountryName,
                u.IsContentLocked, u.ClaimsInvalidatedAt,
                u.ImportedProfileImage == null ? null : new Uri(u.ImportedProfileImage), u.AvatarIsPinned))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetPublicUserIdsFrom(Name country, CancellationToken cancellationToken = default)
    {
        string name = country;
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.User.Where(u => u.IsPublic && u.CountryName == name).Select(u => u.Id).ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetPublicUsersWithGameTag(CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.User.Where(u => u.IsPublic && u.GameTag != null && u.GameTag.Trim() != "")
            .Select(u => new User(u.Id, u.Name, u.IsPublic, u.GameTag, new Uri(u.ProfileImage), u.CountryName,
                u.IsContentLocked, u.ClaimsInvalidatedAt,
                u.ImportedProfileImage == null ? null : new Uri(u.ImportedProfileImage), u.AvatarIsPinned))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetUsersByGameTags(IReadOnlyCollection<string> gameTags,
        CancellationToken cancellationToken = default)
    {
        if (gameTags.Count == 0) return Array.Empty<User>();
        var wanted = gameTags.Select(t => t.Replace(" ", string.Empty)).Distinct().ToArray();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.User
            .Where(u => u.GameTag != null && wanted.Contains(u.GameTag.Replace(" ", "")))
            .Select(u => new User(u.Id, u.Name, u.IsPublic, u.GameTag, new Uri(u.ProfileImage), u.CountryName,
                u.IsContentLocked, u.ClaimsInvalidatedAt,
                u.ImportedProfileImage == null ? null : new Uri(u.ImportedProfileImage), u.AvatarIsPinned))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<User?> GetUser(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.User.Where(u => u.Id == userId)
            .Select(u => new User(u.Id, u.Name, u.IsPublic, u.GameTag, new Uri(u.ProfileImage), u.CountryName,
                u.IsContentLocked, u.ClaimsInvalidatedAt,
                u.ImportedProfileImage == null ? null : new Uri(u.ImportedProfileImage), u.AvatarIsPinned))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IEnumerable<User>> GetUsers(IEnumerable<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.User.Where(u => userIds.Contains(u.Id))
            .Select(u => new User(u.Id, u.Name, u.IsPublic, u.GameTag, new Uri(u.ProfileImage), u.CountryName,
                u.IsContentLocked, u.ClaimsInvalidatedAt,
                u.ImportedProfileImage == null ? null : new Uri(u.ImportedProfileImage), u.AvatarIsPinned)
            ).ToArrayAsync(cancellationToken);
    }

    public async Task<User?> GetUserByExternalLogin(string loginProviderName, string externalId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await (from e in database.ExternalLogin
                join u in database.User on e.UserId equals u.Id
                where e.LoginProvider == loginProviderName
                      && e.ExternalId == externalId
                select new User(u.Id, u.Name, u.IsPublic, u.GameTag, new Uri(u.ProfileImage), u.CountryName,
                    u.IsContentLocked, u.ClaimsInvalidatedAt,
                u.ImportedProfileImage == null ? null : new Uri(u.ImportedProfileImage), u.AvatarIsPinned))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IDictionary<string, string>> GetUserUiSettings(Guid userId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return ReadUiSettings(await StoredUiSettings(database, userId, cancellationToken));
    }

    private static Task<string?> StoredUiSettings(ChartAttemptDbContext database, Guid userId,
        CancellationToken cancellationToken)
    {
        return database.UserSettings.Where(us => us.UserId == userId)
            .Select(us => (string?)us.UiSettings)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static Dictionary<string, string> ReadUiSettings(string? stored)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (stored == null) return result;

        foreach (var (key, value) in JsonSerializer.Deserialize<Dictionary<string, string>>(stored) ?? new())
            result[key] = value;

        return result;
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetUiSetting(string setting, Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var values = new Dictionary<Guid, string>();
        await foreach (var us in ReadSettings(us => us.UiSettings.Contains("\"" + setting + "\""), userId,
                           cancellationToken))
            if (JsonSerializer.Deserialize<Dictionary<string, string>>(us.UiSettings)!.GetValueOrDefault(setting)
                is { } value)
                values[us.UserId] = value;

        return values;
    }

    private async IAsyncEnumerable<UserSettingsEntity> ReadSettings(Expression<Func<UserSettingsEntity, bool>> which,
        Guid? userId, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (userId == null)
        {
            await foreach (var settings in _factory.ReadInSlices<UserSettingsEntity, UserSettingsEntity>(
                               us => us.UserId, all => all.Where(which), SlicesOfSettings, cancellationToken))
                yield return settings;
            yield break;
        }

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await foreach (var settings in database.UserSettings.AsNoTracking().Where(us => us.UserId == userId)
                           .Where(which).AsAsyncEnumerable().WithCancellation(cancellationToken))
            yield return settings;
    }

    public Task SaveUserUiSetting(Guid userId, string setting, string value,
        CancellationToken cancellationToken = default)
    {
        return ChangeUiSettings(userId, settings =>
        {
            settings[setting] = value;
            return true;
        }, cancellationToken);
    }

    public Task ClearUserUiSetting(Guid userId, string setting, CancellationToken cancellationToken = default)
    {
        return ChangeUiSettings(userId, settings => settings.Remove(setting), cancellationToken);
    }

    private async Task ChangeUiSettings(Guid userId, Func<Dictionary<string, string>, bool> change,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        bool isKept;
        do
        {
            var stored = await StoredUiSettings(database, userId, cancellationToken);
            var settings = ReadUiSettings(stored);
            if (!change(settings)) return;

            var changed = JsonSerializer.Serialize(settings);
            isKept = stored == null
                ? await AddFirstUiSettings(database, userId, changed, cancellationToken)
                : await ReplaceUiSettings(database, userId, stored, changed, cancellationToken);
        } while (!isKept);
    }

    private static async Task<bool> AddFirstUiSettings(ChartAttemptDbContext database, Guid userId, string settings,
        CancellationToken cancellationToken)
    {
        database.UserSettings.Add(new UserSettingsEntity { UserId = userId, UiSettings = settings });
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            database.ChangeTracker.Clear();
            if (await database.UserSettings.AnyAsync(us => us.UserId == userId, cancellationToken)) return false;
            throw;
        }
    }

    private static async Task<bool> ReplaceUiSettings(ChartAttemptDbContext database, Guid userId, string stored,
        string changed, CancellationToken cancellationToken)
    {
        return await database.UserSettings
            .Where(us => us.UserId == userId
                         && EF.Functions.Collate(us.UiSettings, "Latin1_General_BIN2") == stored)
            .ExecuteUpdateAsync(us => us.SetProperty(x => x.UiSettings, changed), cancellationToken) > 0;
    }

    public async Task<Guid?> GetUserApiToken(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await database.UserApiToken.FirstOrDefaultAsync(upt => upt.UserId == userId, cancellationToken))
            ?.Token;
    }

    public async Task<User?> GetUserByApiToken(Guid apiToken, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var apiEntity =
            await database.UserApiToken.FirstOrDefaultAsync(api => api.Token == apiToken, cancellationToken);
        if (apiEntity == null) return null;

        apiEntity.CurrentTokenUsageCount++;
        apiEntity.TotalUsageCount++;
        await database.SaveChangesAsync(cancellationToken);
        return await GetUser(apiEntity.UserId, cancellationToken);
    }

    public async Task SetUserApiToken(Guid userId, Guid apiToken, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entity = await database.UserApiToken.FirstOrDefaultAsync(api => api.UserId == userId, cancellationToken);
        if (entity == null)
        {
            await database.UserApiToken.AddAsync(new UserApiTokenEntity
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Token = apiToken,
                CurrentTokenUsageCount = 0,
                TotalUsageCount = 0
            }, cancellationToken);
        }
        else
        {
            await database.UserApiToken.Where(api => api.UserId == userId && api.Id != entity.Id)
                .ExecuteDeleteAsync(cancellationToken);
            entity.CurrentTokenUsageCount = 0;
            entity.Token = apiToken;
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task CreateCountry(CountryRecord country, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Country.AddAsync(new CountryEntity
        {
            ImagePath = country.ImagePath.ToString(),
            Name = country.Name
        }, cancellationToken);

        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<Uri?> GetCountryImage(Name countryName, CancellationToken cancellationToken = default)
    {
        return await _cache.GetOrCreateAsync($"{nameof(EFUserRepository)}__Country__{countryName}__Image", async o =>
        {
            o.AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1);
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var nameString = countryName.ToString();
            var uri = await database.Country.Where(d => d.Name == nameString).FirstOrDefaultAsync(cancellationToken);
            if (uri == null) return null;
            return new Uri(uri.ImagePath,
                UriKind.Absolute);
        });
    }

    public async Task<IReadOnlyDictionary<Name, Uri>> GetCountryImages(CancellationToken cancellationToken = default)
    {
        return (await _cache.GetOrCreateAsync($"{nameof(EFUserRepository)}__Country__Images", async o =>
        {
            o.AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1);
            return (await GetCountries(cancellationToken)).ToDictionary(country => country.Name, country => country.ImagePath);
        }))!;
    }

    public async Task<IEnumerable<CountryRecord>> GetCountries(CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Country.Select(c => new CountryRecord(c.Name, new Uri(c.ImagePath, UriKind.Absolute)))
            .ToArrayAsync(cancellationToken);
    }
}
