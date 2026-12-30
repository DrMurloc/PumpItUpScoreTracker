using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Data.Repositories;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFUserRepositoryTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public EFUserRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-006")]
    public async Task OnlyPublicAccountsWithAGameTagAreReadForTheRollUp()
    {
        var tagged = await Account("MURLOC#1", true);
        await Account("SECRET#1", false);
        await Account("  ", true);
        await Account(null, true);

        var users = await new EFUserRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()))
            .GetPublicUsersWithGameTag();

        Assert.Equal(tagged, Assert.Single(users).Id);

        async Task<Guid> Account(string? tag, bool isPublic)
        {
            var id = await _seed.SeedUserAsync(isPublic: isPublic);
            await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
            await database.User.Where(u => u.Id == id).ExecuteUpdateAsync(u => u.SetProperty(x => x.GameTag, tag));
            return id;
        }
    }

    [Fact]
    public async Task TheAccountsBehindGameTagsAreTheOnesTheDatabaseWouldFindItself()
    {
        foreach (var tag in new[] { "MURLOC #1234", "murloc#1234", " Two Words #7", "KIM#0001", "NONAME#9", " ", "", null })
        foreach (var isPublic in new[] { true, false })
        {
            var id = await _seed.SeedUserAsync(tag == "NONAME#9" ? " " : null, isPublic);
            await using var writing = await _fixture.DbContextFactory.CreateDbContextAsync();
            await writing.User.Where(u => u.Id == id).ExecuteUpdateAsync(u => u.SetProperty(x => x.GameTag, tag));
        }

        var asked = new[] { "Murloc#1234", "twowords# 7", "kim#0001", "NOBODY#1" };
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var bySql = await database.User.Where(u => u.GameTag != null &&
                asked.Select(t => t.Replace(" ", "")).Contains(u.GameTag.Replace(" ", "")))
            .Select(u => u.Id).ToArrayAsync();

        Assert.Equal(8, bySql.Length);
        Assert.Equal(bySql.Order(), (await BuildRepository().GetUsersByGameTags(asked)).Select(u => u.Id).Order());
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    public async Task WhoIsFromACountryAreThePublicAccountsThatHaveIt()
    {
        var (first, second) = (await Account("Peru", true), await Account("Peru", true));
        await Account("Peru", false);
        await Account("Chile", true);
        await Account(null, true);

        var players = await Users.GetPublicUserIdsFrom("Peru");

        Assert.Equal(new[] { first, second }.Order(), players.Order());
    }

    [Fact]
    [Trait("Verifies", "PEERS-003")]
    public async Task OfThousandsAskedForThePublicAccountsAreNamed()
    {
        var (first, second) = (await Account("Peru", true), await Account(null, true));
        var hidden = await Account("Peru", false);
        await Account("Peru", true);
        var strangers = Enumerable.Range(0, 5_000).Select(_ => Guid.NewGuid());

        var players = await Users.GetPublicUserIds([.. strangers, first, second, hidden]);

        Assert.Equal(new[] { first, second }.Order(), players.Order());
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-015")]
    public async Task WhoeverIsAskedForComesTogetherWithThePublicAccountsOfACountryAndAPrivateOneOnlyWhenAskedFor()
    {
        var (peruvian, hidden, chilean) = (await Account("Peru", true), await Account("Peru", false), await Account("Chile", false));
        await Account("Peru", false);
        await Account("Chile", true);

        var players = await Users.GetUsersAndPublicOnesFrom("Peru", [hidden, chilean, Guid.NewGuid()]);

        Assert.Equal(new[] { (peruvian, true), (hidden, false), (chilean, false) }.Order(), players.Select(player => (player.Id, player.IsPublic)).Order());
        Assert.Equal(new[] { peruvian }, (await Users.GetUsersAndPublicOnesFrom("Peru", [])).Select(player => player.Id));
    }

    private EFUserRepository Users => new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));

    private async Task<Guid> Account(string? country, bool isPublic)
    {
        var id = await _seed.SeedUserAsync(isPublic: isPublic);
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.User.Where(u => u.Id == id).ExecuteUpdateAsync(u => u.SetProperty(x => x.CountryName, country));
        return id;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFUserRepository BuildRepository() =>
        new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));

    [Fact]
    public async Task SaveUserPersistsEveryFieldAndGetUserReadsItBack()
    {
        var userId = Guid.NewGuid();
        var claimsTime = new DateTimeOffset(2026, 3, 1, 8, 30, 0, TimeSpan.Zero);
        var user = new User(userId,
            Name: "Alice",
            IsPublic: true,
            GameTag: "AliceTag",
            ProfileImage: new Uri("https://example.invalid/alice.png"),
            Country: Places.UnitedStates,
            IsContentLocked: true,
            ClaimsInvalidatedAt: claimsTime,
            State: UsState.From("OR"));

        await BuildRepository().SaveUser(user);

        var retrieved = await BuildRepository().GetUser(userId);
        Assert.NotNull(retrieved);
        Assert.Equal(userId, retrieved!.Id);
        Assert.Equal("Alice", (string)retrieved.Name);
        Assert.True(retrieved.IsPublic);
        Assert.Equal("AliceTag", (string)retrieved.GameTag!);
        Assert.Equal(new Uri("https://example.invalid/alice.png"), retrieved.ProfileImage);
        Assert.Equal(Places.UnitedStates, (string)retrieved.Country!);
        Assert.Equal("Oregon", retrieved.State!.Name);
        Assert.True(retrieved.IsContentLocked);
        Assert.Equal(claimsTime, retrieved.ClaimsInvalidatedAt);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-026")]
    public async Task EveryReadOfAPlayerKnowsTheirStateUntilASaveTakesIt()
    {
        var player = new User(Guid.NewGuid(), "Alice", true, "ALICE#1", new Uri("https://example.invalid/a.png"),
            Places.UnitedStates, State: UsState.From("OR"));
        var repository = BuildRepository();
        await repository.SaveUser(player with { State = null });
        await repository.SaveUser(player);
        await repository.CreateExternalLogin(player.Id, "discord", "alice");

        Assert.Equal(player, await repository.GetUserByExternalLogin("discord", "alice"));
        Assert.All(new[]
        {
            await repository.GetUsers(new[] { player.Id }), await repository.SearchForUsersByName("alice"),
            await repository.SearchVisibleUsers("alice", 5, Array.Empty<Guid>()), await repository.GetUsersByGameTag("ALICE#1"),
            await repository.GetUsersByGameTags(new[] { "ALICE#1" }), await repository.GetPublicUsersWithGameTag()
        }, found => Assert.Equal(player, Assert.Single(found)));

        await repository.SaveUser(player.LivingIn("Canada", player.State));

        Assert.Null((await repository.GetUser(player.Id))!.State);
    }

    [Fact]
    public async Task SaveUserUpdatesAnExistingRow()
    {
        var userId = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.SaveUser(new User(userId, "Old", true, null,
            new Uri("https://example.invalid/o.png"), null));
        await writer.SaveUser(new User(userId, "New", false, "Tag",
            new Uri("https://example.invalid/n.png"), "JP"));

        var retrieved = await BuildRepository().GetUser(userId);

        Assert.NotNull(retrieved);
        Assert.Equal("New", (string)retrieved!.Name);
        Assert.False(retrieved.IsPublic);
        Assert.Equal("Tag", (string)retrieved.GameTag!);
        Assert.Equal("JP", (string)retrieved.Country!);
    }

    [Fact]
    public async Task GetUserReturnsNullWhenNoSuchUser()
    {
        var retrieved = await BuildRepository().GetUser(Guid.NewGuid());

        Assert.Null(retrieved);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-016")]
    public async Task SearchForUsersByNameMatchesSubstringsCaseInsensitive()
    {
        var writer = BuildRepository();
        await writer.SaveUser(new User(Guid.NewGuid(), "Alice", true, null,
            new Uri("https://example.invalid/a.png"), null));
        await writer.SaveUser(new User(Guid.NewGuid(), "Bob", true, null,
            new Uri("https://example.invalid/b.png"), null));
        await writer.SaveUser(new User(Guid.NewGuid(), "Calice", true, null,
            new Uri("https://example.invalid/c.png"), null));

        var results = (await BuildRepository().SearchForUsersByName("alic")).ToList();

        Assert.Equal(2, results.Count);
        Assert.Contains(results, u => (string)u.Name == "Alice");
        Assert.Contains(results, u => (string)u.Name == "Calice");
    }

    private async Task<Guid> Player(string name, bool isPublic = true, string? gameTag = null)
    {
        var id = Guid.NewGuid();
        await BuildRepository().SaveUser(new User(id, name, isPublic, gameTag,
            new Uri("https://example.invalid/p.png"), null));
        return id;
    }

    [Fact]
    [Trait("Verifies", "SEARCH-007")]
    public async Task SearchVisibleUsersRanksExactThenPrefixThenContains()
    {
        await Player("Andy");
        await Player("Ed");
        await Player("Dave");
        await Player("D");
        await Player("Bob");

        var hits = await BuildRepository().SearchVisibleUsers("d", 10, Array.Empty<Guid>());

        Assert.Equal(new[] { "D", "Dave", "Andy", "Ed" }, hits.Select(u => (string)u.Name));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-007")]
    public async Task SearchVisibleUsersMatchesTheGameTagToo()
    {
        await Player("Zed", gameTag: "ROXY#3");
        await Player("Roxanne");

        var hits = await BuildRepository().SearchVisibleUsers("roxy", 10, Array.Empty<Guid>());

        Assert.Equal(new[] { "Zed" }, hits.Select(u => (string)u.Name));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-007")]
    public async Task SearchVisibleUsersFindsAPlayerNamedWithASingleSymbolOrEmoji()
    {
        await Player("!");
        await Player("😀");
        await Player("!Bang");

        var bang = await BuildRepository().SearchVisibleUsers("!", 10, Array.Empty<Guid>());
        var smiley = await BuildRepository().SearchVisibleUsers("😀", 10, Array.Empty<Guid>());

        Assert.Equal(new[] { "!", "!Bang" }, bang.Select(u => (string)u.Name));
        Assert.Equal(new[] { "😀" }, smiley.Select(u => (string)u.Name));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-007")]
    public async Task SearchVisibleUsersHidesAPrivatePlayerUnlessTheyAreInTheAllowance()
    {
        var hidden = await Player("Private Pete", isPublic: false);
        await Player("Public Pat");

        var withoutAllowance = await BuildRepository().SearchVisibleUsers("p", 10, Array.Empty<Guid>());
        var withAllowance = await BuildRepository().SearchVisibleUsers("p", 10, new[] { hidden });

        Assert.Equal(new[] { "Public Pat" }, withoutAllowance.Select(u => (string)u.Name));
        Assert.Equal(new[] { "Private Pete", "Public Pat" }, withAllowance.Select(u => (string)u.Name));
    }

    [Fact]
    public async Task SearchVisibleUsersCapsInSqlAndAsksNothingForABlankTerm()
    {
        for (var i = 0; i < 5; i++) await Player($"Cap{i}");

        Assert.Equal(2, (await BuildRepository().SearchVisibleUsers("cap", 2, Array.Empty<Guid>())).Count);
        Assert.Empty(await BuildRepository().SearchVisibleUsers("  ", 10, Array.Empty<Guid>()));
        Assert.Empty(await BuildRepository().SearchVisibleUsers("cap", 0, Array.Empty<Guid>()));
    }

    [Fact]
    public async Task GetUserByExternalLoginResolvesAfterCreateExternalLogin()
    {
        var userId = await _seed.SeedUserAsync(name: "OAuthUser");
        await BuildRepository().CreateExternalLogin(userId, "discord", "external-id-123");

        var retrieved = await BuildRepository().GetUserByExternalLogin("discord", "external-id-123");

        Assert.NotNull(retrieved);
        Assert.Equal(userId, retrieved!.Id);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-014")]
    public async Task ASavedSettingJoinsTheOthersAndReplacesOnlyItself()
    {
        var userId = await _seed.SeedUserAsync();

        await BuildRepository().SaveUserUiSetting(userId, "theme", "dark");
        await BuildRepository().SaveUserUiSetting(userId, "PreviousPageCount", "42");
        await BuildRepository().SaveUserUiSetting(userId, "THEME", "Líght \"☆\"");

        var retrieved = await BuildRepository().GetUserUiSettings(userId);
        Assert.Equal(2, retrieved.Count);
        Assert.Equal("Líght \"☆\"", retrieved["theme"]);
        Assert.Equal("42", retrieved["PreviousPageCount"]);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-014")]
    public async Task AClearedSettingLeavesTheOthersAndClearingANeverSavedOneChangesNothing()
    {
        var userId = await _seed.SeedUserAsync();
        await BuildRepository().ClearUserUiSetting(userId, "Culture");
        Assert.Empty(await BuildRepository().GetUserUiSettings(userId));

        await BuildRepository().SaveUserUiSetting(userId, "Culture", "en-US");
        await BuildRepository().SaveUserUiSetting(userId, "theme", "dark");
        await BuildRepository().ClearUserUiSetting(userId, "Culture");
        await BuildRepository().ClearUserUiSetting(userId, "NeverSaved");

        Assert.Equal(new Dictionary<string, string> { ["theme"] = "dark" },
            await BuildRepository().GetUserUiSettings(userId));
    }

    [Fact]
    [Trait("Verifies", "CURMIX-006")]
    [Trait("Verifies", "LANG-004")]
    [Trait("Verifies", "NAV-009")]
    [Trait("Verifies", "ACCOUNT-014")]
    public async Task SettingsAreReadOnceAndASavedOrClearedOneIsThereForTheNextPage()
    {
        var (userId, stranger) = (await _seed.SeedUserAsync(), await _seed.SeedUserAsync());
        var watch = new ReadWatch();
        var site = new EFUserRepository(watch.On(_fixture), new MemoryCache(new MemoryCacheOptions()));
        await site.SaveUserUiSetting(userId, "Universal__CurrentMix", "Phoenix");
        Assert.Equal("Phoenix", (await site.GetUserUiSettings(userId))["universal__currentmix"]);

        watch.Reads.Clear();
        Assert.Equal("Phoenix", (await site.GetUserUiSettings(userId))["Universal__CurrentMix"]);
        Assert.Empty(watch.Reads);
        Assert.Empty(await site.GetUserUiSettings(stranger));

        await site.SaveUserUiSetting(userId, "Universal__CurrentMix", "Phoenix2");
        Assert.Equal("Phoenix2", (await site.GetUserUiSettings(userId))["Universal__CurrentMix"]);
        await site.ClearUserUiSetting(userId, "Universal__CurrentMix");
        Assert.Empty(await site.GetUserUiSettings(userId));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "ACCOUNT-014")]
    public async Task ASaveThePlayerLeftOnceItWasWrittenIsThereForTheNextPageToo(bool hasSettingsAlready)
    {
        var userId = await _seed.SeedUserAsync();
        if (hasSettingsAlready) await BuildRepository().SaveUserUiSetting(userId, "TierLists__Level", "20");
        var memory = new MemoryCache(new MemoryCacheOptions());
        var site = new EFUserRepository(_fixture.DbContextFactory, memory);
        Assert.Equal(hasSettingsAlready ? 1 : 0, (await site.GetUserUiSettings(userId)).Count);
        var left = new SqlWatch { AfterChange = _ => throw new CutOffException() };

        await Record.ExceptionAsync(() =>
            new EFUserRepository(left.On(_fixture), memory).SaveUserUiSetting(userId, "TierLists__Level", "21"));

        Assert.Equal("21", (await site.GetUserUiSettings(userId))["TierLists__Level"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "ACCOUNT-014")]
    public async Task SettingsSavedAtTheSameMomentAreAllKept(bool hasSettingsAlready)
    {
        var userId = await _seed.SeedUserAsync();
        if (hasSettingsAlready) await BuildRepository().SaveUserUiSetting(userId, "theme", "dark");
        await using var holder = await _fixture.DbContextFactory.CreateDbContextAsync();
        await using var hold = await holder.Database.BeginTransactionAsync();
        await holder.Database.ExecuteSqlRawAsync(
            "SELECT TOP (1) 1 FROM scores.UserSettings WITH (TABLOCK, HOLDLOCK)");

        var saves = new[]
        {
            BuildRepository().SaveUserUiSetting(userId, "NoticeSeen", "true"),
            BuildRepository().SaveUserUiSetting(userId, "Universal__CurrentMix", "Phoenix"),
            BuildRepository().SaveUserUiSetting(userId, "Universal__SetupCompleted", "true")
        };
        await SavesHeldBack(saves.Length);
        await hold.CommitAsync();
        await Task.WhenAll(saves);

        var kept = await BuildRepository().GetUserUiSettings(userId);
        Assert.Equal("true", kept["NoticeSeen"]);
        Assert.Equal("Phoenix", kept["Universal__CurrentMix"]);
        Assert.Equal("true", kept["Universal__SetupCompleted"]);
        Assert.Equal(hasSettingsAlready ? 4 : 3, kept.Count);
    }

    private async Task SavesHeldBack(int count)
    {
        await using var spy = await _fixture.DbContextFactory.CreateDbContextAsync();
        var giveUp = DateTime.UtcNow.AddSeconds(20);
        while (await spy.Database.SqlQueryRaw<int>(
                       "SELECT COUNT(*) AS Value FROM sys.dm_exec_requests WHERE blocking_session_id <> 0 AND database_id = DB_ID()")
                   .SingleAsync() < count)
        {
            Assert.True(DateTime.UtcNow < giveUp, "the saves never waited for each other");
            await Task.Delay(50);
        }
    }

    [Fact]
    public async Task OneSettingIsReadForThoseAskedForWhoHaveIt()
    {
        var on = await _seed.SeedUserAsync();
        var alsoOn = await _seed.SeedUserAsync();
        var another = await _seed.SeedUserAsync();
        await BuildRepository().SaveUserUiSetting(on, "Universal__HardmodeOptIn", "true");
        await BuildRepository().SaveUserUiSetting(on, "theme", "dark");
        await BuildRepository().SaveUserUiSetting(alsoOn, "Universal__HardmodeOptIn", "yes");
        await BuildRepository().SaveUserUiSetting(another, "UniversalXXHardmodeOptIn", "true");
        await BuildRepository().SaveUserUiSetting(another, "note", "Universal__HardmodeOptIn");

        Assert.Equal(new Dictionary<Guid, string> { [on] = "true", [alsoOn] = "yes" },
            await BuildRepository().GetUiSetting("Universal__HardmodeOptIn", [on, alsoOn, another, Guid.NewGuid()]));
        Assert.Equal(new Dictionary<Guid, string> { [alsoOn] = "yes" },
            await BuildRepository().GetUiSetting("Universal__HardmodeOptIn", [alsoOn]));
    }

    [Fact]
    public async Task GetUserByApiTokenReturnsTheLinkedUser()
    {
        var userId = await _seed.SeedUserAsync(name: "TokenUser");
        var token = Guid.NewGuid();
        await BuildRepository().SetUserApiToken(userId, token);

        var retrieved = await BuildRepository().GetUserByApiToken(token);

        Assert.NotNull(retrieved);
        Assert.Equal(userId, retrieved!.Id);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-013")]
    public async Task ANewTokenReplacesEveryTokenThePlayerHad()
    {
        var userId = await _seed.SeedUserAsync(name: "TokenUser");
        var another = await _seed.SeedUserAsync(name: "AnotherTokenUser");
        var stored = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        var anothersToken = Guid.NewGuid();
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            database.UserApiToken.AddRange(stored.Select(token => new UserApiTokenEntity
                { Id = Guid.NewGuid(), UserId = userId, Token = token }));
            await database.SaveChangesAsync();
        }

        await BuildRepository().SetUserApiToken(another, anothersToken);

        var first = Guid.NewGuid();
        await BuildRepository().SetUserApiToken(userId, first);
        var second = Guid.NewGuid();
        await BuildRepository().SetUserApiToken(userId, second);

        foreach (var old in stored.Append(first))
            Assert.Null(await BuildRepository().GetUserByApiToken(old));
        Assert.Equal(userId, (await BuildRepository().GetUserByApiToken(second))!.Id);
        Assert.Equal(second, await BuildRepository().GetUserApiToken(userId));
        Assert.Equal(another, (await BuildRepository().GetUserByApiToken(anothersToken))!.Id);
    }

    [Fact]
    [Trait("Verifies", "SIGNIN-013")]
    public async Task OnlyAnAccountMarkedInTheDatabaseIsFoundByItsTokenAndSavingItKeepsTheMark()
    {
        var marked = await _seed.SeedUserAsync(name: "Marked");
        var unmarked = await _seed.SeedUserAsync(name: "Unmarked");
        var (token, unmarkedsToken) = (Guid.NewGuid(), Guid.NewGuid());
        await BuildRepository().SetUserApiToken(marked, token);
        await BuildRepository().SetUserApiToken(unmarked, unmarkedsToken);
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
            await database.User.Where(user => user.Id == marked).ExecuteUpdateAsync(user => user.SetProperty(u => u.SignsInWithToken, true));

        await BuildRepository().SaveUser((await BuildRepository().GetUser(marked))!);

        Assert.Equal(marked, (await BuildRepository().GetUserWhoSignsInWithToken(token))?.Id);
        Assert.Null(await BuildRepository().GetUserWhoSignsInWithToken(unmarkedsToken));
        Assert.Null(await BuildRepository().GetUserWhoSignsInWithToken(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetUserByApiTokenReturnsNullWhenTokenIsUnknown()
    {
        var retrieved = await BuildRepository().GetUserByApiToken(Guid.NewGuid());

        Assert.Null(retrieved);
    }
}
