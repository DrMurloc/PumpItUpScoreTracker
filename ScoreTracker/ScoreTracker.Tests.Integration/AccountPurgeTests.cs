using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Wiring;
using ScoreTracker.ChartIntelligence.Wiring;
using ScoreTracker.Communities.Infrastructure.Entities;
using ScoreTracker.Communities.Wiring;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Repositories;
using ScoreTracker.EventCompetition.Wiring;
using ScoreTracker.HomePage.Wiring;
using ScoreTracker.Identity.Wiring;
using ScoreTracker.Leaderboards.Wiring;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.PlayerProgress.Wiring;
using ScoreTracker.Randomizer.Wiring;
using ScoreTracker.Recaps.Wiring;
using ScoreTracker.ScoreLedger.Wiring;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;
using ScoreTracker.WeeklyChallenge.Wiring;
using CommunitiesPurge = ScoreTracker.Communities.Infrastructure.EFAccountPurgeRepository;
using IdentityPurge = ScoreTracker.Identity.Infrastructure.EFAccountPurgeRepository;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class AccountPurgeTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 8, 2, 0, 0, 0, TimeSpan.Zero);

    private static readonly (string Name, Assembly Assembly)[] Verticals =
    {
        ("ScoreLedger", typeof(ScoreLedgerModelContribution).Assembly),
        ("PlayerProgress", typeof(PlayerProgressModelContribution).Assembly),
        ("ChartIntelligence", typeof(ChartIntelligenceModelContribution).Assembly),
        ("WeeklyChallenge", typeof(WeeklyChallengeModelContribution).Assembly),
        ("EventCompetition", typeof(EventCompetitionModelContribution).Assembly),
        ("Communities", typeof(CommunitiesModelContribution).Assembly),
        ("Randomizer", typeof(RandomizerModelContribution).Assembly),
        ("HomePage", typeof(HomePageModelContribution).Assembly),
        ("Identity", typeof(IdentityModelContribution).Assembly),
        ("Leaderboards", typeof(LeaderboardsModelContribution).Assembly),
        ("Recaps", typeof(RecapsModelContribution).Assembly),
        ("Catalog", typeof(CatalogModelContribution).Assembly),
        ("OfficialMirror", typeof(OfficialMirrorModelContribution).Assembly)
    };

    private readonly SqlServerFixture _fixture;

    public AccountPurgeTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "WEEKLY-023")]
    [Trait("Verifies", "PURGE-004")]
    public async Task EveryVerticalsPurgeRunsAgainstTheRealSchema()
    {
        var userId = await new TestDataSeeder(_fixture.DbContextFactory).SeedUserAsync();

        var failures = await RunEveryPurge(userId);

        Assert.True(failures.Count == 0,
            "These purges throw against a real database, so a deleted account keeps the data they " +
            "were supposed to remove — and every suite that only checks the manifests stays green: " +
            string.Join(" | ", failures));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-023")]
    [Trait("Verifies", "CHARTS-021")]
    [Trait("Verifies", "BIGWIN-013")]
    [Trait("Verifies", "PURGE-004")]
    [Trait("Verifies", "PRESET-011")]
    [Trait("Verifies", "RAND-014")]
    [Trait("Verifies", "TOURN-009")]
    public async Task APurgeTakesEveryRowItOwnsAndNoRowItDoesNot()
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var decoy = await seeder.SeedUserAsync();
        var bystander = await seeder.SeedUserAsync();
        var stranger = await seeder.SeedUserAsync();

        var chartId = await seeder.SeedPhoenixChartAsync();
        var boardId = await seeder.SeedMoMBoardAsync();

        var manifest = ManifestTypes();
        var unplantable = new List<string>();
        foreach (var type in manifest)
        {
            var failure = await TryPlant(type, decoy, bystander, chartId, boardId);
            if (failure is not null) unplantable.Add(failure);

            if (type.GetProperty("SeasonId") is not null)
            {
                failure = await TryPlant(type, decoy, bystander, chartId, boardId, season: 20264);
                if (failure is not null) unplantable.Add(failure);
            }
        }

        Assert.True(unplantable.Count == 0,
            "These manifest types could not be given a probe row, so nothing below asserts anything " +
            $"about them: {string.Join(" | ", unplantable)}");

        var planted = await CountRows(manifest);
        var missing = planted.Where(p => p.Value == 0).Select(p => p.Key.Name).ToArray();
        Assert.True(missing.Length == 0, $"Probe rows did not land for: {string.Join(", ", missing)}");

        foreach (var innocent in new[] { stranger, bystander })
        {
            Assert.Empty(await RunEveryPurge(innocent));
            var after = await CountRows(manifest);
            var lost = after.Where(a => a.Value < planted[a.Key])
                .Select(a => $"{a.Key.Name} {planted[a.Key]}->{a.Value}").ToArray();
            Assert.True(lost.Length == 0,
                "Purging an account that does not own these rows deleted them anyway — the delete is " +
                "keyed to the wrong column, or to no column at all: " + string.Join(", ", lost));
        }

        Assert.Empty(await RunEveryPurge(decoy));

        var remaining = (await CountRows(manifest)).Where(r => r.Value > 0)
            .Select(r => $"{r.Key.Name} ({r.Value})").ToArray();
        Assert.True(remaining.Length == 0,
            "These rows belonged to the purged account and survived, so a deleted account keeps " +
            $"data it was promised would go: {string.Join(", ", remaining)}");
    }

    [Fact]
    [Trait("Verifies", "PURGE-004")]
    public async Task APurgeLeavesTheRowsOfASecondPlayerInEveryTable()
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var leaver = await seeder.SeedUserAsync();
        var stayer = await seeder.SeedUserAsync();
        var bystander = await seeder.SeedUserAsync();
        var chartId = await seeder.SeedPhoenixChartAsync();
        var boardId = await seeder.SeedMoMBoardAsync();

        var manifest = ManifestTypes();
        var unplantable = new List<string>();
        foreach (var type in manifest)
        foreach (var (owner, text) in new[] { (leaver, "t"), (stayer, "s") })
        {
            var failure = await TryPlant(type, owner, bystander, chartId, boardId, text: text);
            if (failure is not null) unplantable.Add(failure);
        }

        Assert.Empty(unplantable);
        var before = await RowsOf(stayer, manifest);
        Assert.DoesNotContain(before, table => table.Value.Rows == 0);

        Assert.Empty(await RunEveryPurge(leaver));

        Assert.Equal(before, await RowsOf(stayer, manifest));
        Assert.DoesNotContain(await RowsOf(leaver, manifest), table => table.Value.Rows > 0);
    }

    private static IReadOnlyList<Type> ManifestTypes()
    {
        var declared = new List<Type>();
        foreach (var (name, assembly) in Verticals)
        {
            var repository = assembly.GetType($"ScoreTracker.{name}.Infrastructure.EFAccountPurgeRepository");
            var manifest = repository?.GetField("UserOwned", BindingFlags.NonPublic | BindingFlags.Static);
            if (manifest is null) continue;
            declared.AddRange((Type[])manifest.GetValue(null)!);
        }

        return declared.Distinct().ToArray();
    }

    private async Task<string?> TryPlant(Type type, Guid ownerId, Guid bystanderId, Guid chartId, Guid boardId,
        short season = 0, string text = "t")
    {
        try
        {
            await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
            var mapped = database.Model.FindEntityType(type)!;
            var owningColumn = OwningColumn(type, mapped);
            var instance = Activator.CreateInstance(type)!;

            foreach (var property in mapped.GetProperties())
            {
                if (property.PropertyInfo is not { CanWrite: true } slot) continue;
                var clr = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                var current = slot.GetValue(instance);

                if (property.Name == owningColumn) slot.SetValue(instance, ownerId);
                else if (clr == typeof(short) && property.Name == "SeasonId") slot.SetValue(instance, season);
                else if (clr == typeof(Guid) && property.Name.EndsWith("UserId", StringComparison.Ordinal))
                    slot.SetValue(instance, bystanderId);
                else if (clr == typeof(Guid) && property.Name == "ChartId") slot.SetValue(instance, chartId);
                else if (clr == typeof(Guid) && property.Name == "MixId")
                    slot.SetValue(instance, TestDataSeeder.PhoenixMixId);
                else if (clr == typeof(Guid) && property.Name == "BoardId") slot.SetValue(instance, boardId);
                else if (property.IsPrimaryKey() && clr == typeof(Guid) &&
                         property.ValueGenerated == ValueGenerated.Never)
                    slot.SetValue(instance, Guid.NewGuid());
                else if (clr == typeof(Guid) && property.IsUniqueIndex()) slot.SetValue(instance, Guid.NewGuid());
                else if (clr == typeof(TimeSpan) && current is not null) slot.SetValue(instance, TimeSpan.Zero);
                else if (clr == typeof(DateTime) && current is not null) slot.SetValue(instance, Now.UtcDateTime);
                else if (clr == typeof(DateTimeOffset) && current is not null) slot.SetValue(instance, Now);
                else if (property.IsNullable || current is not null) continue;
                else if (clr == typeof(string)) slot.SetValue(instance, text);
                else if (clr == typeof(byte[])) slot.SetValue(instance, new byte[] { 1 });
            }

            database.Add(instance);
            await database.SaveChangesAsync();
            return null;
        }
        catch (Exception exception)
        {
            return $"{type.Name}: {(exception.InnerException ?? exception).Message}";
        }
    }

    private static string OwningColumn(Type type, IEntityType mapped)
    {
        var declared = type.GetCustomAttribute<PurgeKeyAttribute>()?.PropertyName;
        if (declared is not null) return declared;
        return mapped.GetProperties().Single(p =>
            (p.ClrType == typeof(Guid) || p.ClrType == typeof(Guid?)) &&
            p.Name.EndsWith("UserId", StringComparison.Ordinal)).Name;
    }

    private async Task<Dictionary<Type, int>> CountRows(IEnumerable<Type> types)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var counts = new Dictionary<Type, int>();
        foreach (var type in types)
        {
            var mapped = database.Model.FindEntityType(type)!;
            var table = $"[{mapped.GetSchema() ?? "scores"}].[{mapped.GetTableName()}]";
            counts[type] = await database.Database
                .SqlQueryRaw<int>($"SELECT COUNT(*) AS Value FROM {table}").SingleAsync();
        }

        return counts;
    }

    private async Task<Dictionary<string, (int Rows, int Checksum)>> RowsOf(Guid owner, IEnumerable<Type> types)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var rows = new Dictionary<string, (int, int)>();
        foreach (var type in types)
        {
            var mapped = database.Model.FindEntityType(type)!;
            var owned = $"FROM [{mapped.GetSchema()}].[{mapped.GetTableName()}] " +
                        $"WHERE [{mapped.FindProperty(OwningColumn(type, mapped))!.GetColumnName()}] = {{0}}";
            rows[type.Name] = (
                await database.Database.SqlQueryRaw<int>($"SELECT COUNT(*) AS Value {owned}", owner).SingleAsync(),
                await database.Database.SqlQueryRaw<int>(
                    $"SELECT ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) AS Value {owned}", owner).SingleAsync());
        }

        return rows;
    }

    private async Task<List<string>> RunEveryPurge(Guid userId)
    {
        var failures = new List<string>();
        foreach (var (name, assembly) in Verticals)
        {
            var repositoryType = assembly.GetType($"ScoreTracker.{name}.Infrastructure.EFAccountPurgeRepository");
            if (repositoryType is null) continue;

            var repository = Construct(repositoryType);
            foreach (var purge in PurgeMethods(repositoryType))
                try
                {
                    await (Task)purge.Invoke(repository, new object[] { userId, CancellationToken.None })!;
                }
                catch (Exception exception)
                {
                    var actual = exception is TargetInvocationException { InnerException: { } inner } ? inner : exception;
                    failures.Add($"{name}.{purge.Name}: {actual.Message}");
                }
        }

        return failures;
    }

    [Fact]
    [Trait("Verifies", "PURGE-008")]
    public async Task ADeletedAccountTakesItsStateAlong()
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var (leaver, stayer) = (await seeder.SeedUserAsync(), await seeder.SeedUserAsync());
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.User.ExecuteUpdateAsync(u => u.SetProperty(x => x.CountryName, Places.UnitedStates).SetProperty(x => x.State, "OR"));

        await new IdentityPurge(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())).DeleteUser(leaver);

        Assert.Equal(stayer, Assert.Single(await database.User.AsNoTracking().Where(u => u.State != null).ToListAsync()).Id);
    }

    [Fact]
    [Trait("Verifies", "PURGE-003")]
    public async Task APurgedAccountsRememberedChoicesAreGoneFromTheNextRead()
    {
        var leaver = await new TestDataSeeder(_fixture.DbContextFactory).SeedUserAsync();
        var kept = new MemoryCache(new MemoryCacheOptions());
        var users = new EFUserRepository(_fixture.DbContextFactory, kept);
        await users.SaveUserUiSetting(leaver, "Culture", "ja-JP");
        Assert.Single(await users.GetUserUiSettings(leaver));

        await new IdentityPurge(_fixture.DbContextFactory, kept).DeleteIdentityData(leaver);

        Assert.Empty(await users.GetUserUiSettings(leaver));
    }

    [Fact]
    [Trait("Verifies", "PURGE-005")]
    public async Task PurgingAnAccountTakesItsOwnSeatAndLeavesTheSeatsItGranted()
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var purged = await seeder.SeedUserAsync();
        var survivor = await seeder.SeedUserAsync();
        var communityId = Guid.NewGuid();

        await using (var seed = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            seed.Set<CommunityMembershipEntity>().AddRange(
                new CommunityMembershipEntity
                {
                    Id = Guid.NewGuid(), CommunityId = communityId, UserId = purged, Role = "Member"
                },
                new CommunityMembershipEntity
                {
                    Id = Guid.NewGuid(), CommunityId = communityId, UserId = survivor, Role = "Admin",
                    Permissions = 13, GrantedByUserId = purged
                });
            seed.Set<CommunityHighlightEntity>().Add(new CommunityHighlightEntity
            {
                Id = Guid.NewGuid(), EventId = Guid.NewGuid(), CommunityId = communityId, UserId = purged,
                MixId = TestDataSeeder.PhoenixMixId, OccurredAt = Now, Payload = "[]", SchemaVersion = 1
            });
            await seed.SaveChangesAsync();
        }

        await new CommunitiesPurge(_fixture.DbContextFactory).DeleteAllForUser(purged, CancellationToken.None);

        await using var after = await _fixture.DbContextFactory.CreateDbContextAsync();
        var remaining = await after.Set<CommunityMembershipEntity>().ToListAsync();
        var kept = Assert.Single(remaining);
        Assert.Equal(survivor, kept.UserId);
        Assert.Equal("Admin", kept.Role);
        Assert.Null(kept.GrantedByUserId);
        Assert.Empty(await after.Set<CommunityHighlightEntity>().ToListAsync());
    }

    [Fact]
    public async Task PurgingAnAccountLeavesGrantsMadeByOtherPeopleAlone()
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var purged = await seeder.SeedUserAsync();
        var granter = await seeder.SeedUserAsync();
        var member = await seeder.SeedUserAsync();

        await using (var seed = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            seed.Set<CommunityMembershipEntity>().Add(new CommunityMembershipEntity
            {
                Id = Guid.NewGuid(), CommunityId = Guid.NewGuid(), UserId = member, Role = "Admin",
                GrantedByUserId = granter
            });
            await seed.SaveChangesAsync();
        }

        await new CommunitiesPurge(_fixture.DbContextFactory).DeleteAllForUser(purged, CancellationToken.None);

        await using var after = await _fixture.DbContextFactory.CreateDbContextAsync();
        var kept = Assert.Single(await after.Set<CommunityMembershipEntity>().ToListAsync());
        Assert.Equal(granter, kept.GrantedByUserId);
    }

    private static IEnumerable<MethodInfo> PurgeMethods(Type repositoryType)
    {
        return repositoryType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.Name != nameof(ChartAttemptDbContext.Dispose) && m.Name != "DeleteUser")
            .Where(m => m.ReturnType == typeof(Task))
            .Where(m => m.GetParameters() is [{ ParameterType: var first }, { ParameterType: var second }] &&
                        first == typeof(Guid) && second == typeof(CancellationToken))
            .OrderBy(m => m.Name, StringComparer.Ordinal);
    }

    private object Construct(Type repositoryType)
    {
        var constructor = repositoryType.GetConstructors().Single();
        var arguments = constructor.GetParameters().Select(object (parameter) =>
        {
            if (parameter.ParameterType == typeof(IDbContextFactory<ChartAttemptDbContext>))
                return _fixture.DbContextFactory;
            if (parameter.ParameterType == typeof(IMemoryCache))
                return new MemoryCache(new MemoryCacheOptions());
            throw new InvalidOperationException(
                $"{repositoryType.Name} takes a {parameter.ParameterType.Name} this test does not know " +
                "how to supply. Add it here — a purge repository the sweep cannot construct is a " +
                "purge the sweep silently stops covering.");
        }).ToArray();
        return constructor.Invoke(arguments);
    }
}
