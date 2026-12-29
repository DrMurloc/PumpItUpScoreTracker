using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.Randomizer.Infrastructure;
using ScoreTracker.Randomizer.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFRandomizerRepositoryTests : IAsyncLifetime
{
    private static readonly DrawPlan Plan = DrawPlan.From([DrawBucket.From(1, 4, "level = D24")]);

    private readonly SqlServerFixture _fixture;
    private readonly EFRandomizerRepository _settings;
    private readonly Guid _tournament = Guid.NewGuid();
    private readonly User _user;

    public EFRandomizerRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _user = new User(Guid.NewGuid(), "PlayerOne", true, null, new Uri("https://example.invalid/a.png"), null);
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(_user);
        _settings = new EFRandomizerRepository(fixture.DbContextFactory, Options.Create(new JsonSerializerOptions()),
            currentUser.Object);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "DRAWPLAN-012")]
    public async Task SettingsFromBeforeThereWerePlansAreReadAsOneAndStayAsTheyWere()
    {
        await Save(20);
        var json = await JsonOf("Finals");

        Assert.Equal(["3 level = S20", "3 level = S20", "3 level = S20"], await PlansRead());
        Assert.Equal(json, await JsonOf("Finals"));
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Null((await database.Set<UserRandomSettingsEntity>().SingleAsync()).Plan);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-012")]
    public async Task APresetSavedOnTodaysPageAgainShowsItsNewSettingsAndNotItsOldPlan()
    {
        await Save(20);
        await SetPlan(PlanJson.Write(Plan));
        Assert.Equal(["4 level = D24", "4 level = D24", "4 level = D24"], await PlansRead());

        await Save(21);

        Assert.Equal(["3 level = S21", "3 level = S21", "3 level = S21"], await PlansRead());
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-001")]
    public async Task ANameThatWaitsForItsDrawHasNoPlan()
    {
        await Save(20);
        await SetPlan("""{"Buckets":[],"Order":"Shuffled","OneChartPerSong":true,"ChartsCanComeTwice":false}""");

        Assert.Equal(["waits", "waits", "waits"], await PlansRead());
    }

    [Fact]
    [Trait("Verifies", "PRESET-001")]
    [Trait("Verifies", "PRESET-002")]
    [Trait("Verifies", "PRESET-007")]
    public async Task OneNameOnTwoMixesIsTwoPresetsAndEachIsSavedAlone()
    {
        Assert.False(await _settings.SavePreset(_user.Id, "Finals", PlanOf("level = S23"), MixEnum.Phoenix, default));
        var link = await _settings.EnsureShareToken(_user.Id, "Finals", MixEnum.Phoenix, null, default);

        Assert.False(await _settings.SavePreset(_user.Id, "Finals", PlanOf("level = S24"), MixEnum.Phoenix2, default));
        Assert.True(await _settings.SavePreset(_user.Id, "finals", PlanOf("level = S25"), MixEnum.Phoenix2, default));

        Assert.Equal(["Phoenix Finals level = S23", "Phoenix2 Finals level = S25"], await PresetsOf(_user.Id));
        Assert.Equal("level = S23", (await Shared(link))!.Plan!.Buckets[0].Filter);
    }

    [Fact]
    [Trait("Verifies", "PRESET-002")]
    public async Task APresetFromBeforeThereWerePlansKeepsItsSettingsWhenItIsSavedAgain()
    {
        await Save(20);
        var json = await JsonOf("Finals");

        Assert.True(await _settings.SavePreset(_user.Id, "FINALS", PlanOf("level = D26"), MixEnum.Phoenix2, default));

        Assert.Equal(["Phoenix2 Finals level = D26"], await PresetsOf(_user.Id));
        Assert.Equal(json, await JsonOf("Finals"));
    }

    [Fact]
    [Trait("Verifies", "PRESET-002")]
    [Trait("Verifies", "PRESET-009")]
    public async Task APlayerWithAHundredPresetsSavesNoOtherAndKeepsThemAll()
    {
        for (var number = 1; number <= 100; number++)
            await _settings.SavePreset(_user.Id, $"Pool {number}", Plan, number % 2 == 0 ? MixEnum.Phoenix : MixEnum.Phoenix2, default);
        var friend = Guid.NewGuid();
        foreach (var name in new[] { "Pool 1", "Finals" }) await _settings.SavePreset(friend, name, PlanOf("level = S25"), MixEnum.Phoenix2, default);
        var (same, another) = (await _settings.EnsureShareToken(friend, "Pool 1", MixEnum.Phoenix2, null, default),
            await _settings.EnsureShareToken(friend, "Finals", MixEnum.Phoenix2, null, default));

        var refusals = new[]
        {
            await Assert.ThrowsAsync<RandomizerException>(() => _settings.SavePreset(_user.Id, "Finals", Plan, MixEnum.Phoenix2, default)),
            await Assert.ThrowsAsync<RandomizerException>(() => _settings.CopyPreset(_user.Id, another, default))
        };
        Assert.True(await _settings.SavePreset(_user.Id, "pool 3", PlanOf("level = S23"), MixEnum.Phoenix2, default));
        Assert.True(await _settings.CopyPreset(_user.Id, same, default));

        Assert.All(refusals, refusal => Assert.Equal("A player has 100 presets at most.", refusal.Message));
        var kept = await PresetsOf(_user.Id);
        Assert.Equal(100, kept.Length);
        Assert.Contains("Phoenix2 Pool 3 level = S23", kept);
        Assert.Contains("Phoenix2 Pool 1 level = S25", kept);
        await SaveOnTodaysPage(MixEnum.Phoenix2);
        Assert.Equal(101, (await PresetsOf(_user.Id)).Length);
    }

    [Fact]
    [Trait("Verifies", "PRESET-005")]
    [Trait("Verifies", "PRESET-007")]
    public async Task DeletingAPresetLeavesTheOneOfItsNameOnAnotherMix()
    {
        await _settings.SavePreset(_user.Id, "Finals", PlanOf("level = S23"), MixEnum.Phoenix, default);
        await _settings.SavePreset(_user.Id, "Finals", PlanOf("level = S24"), MixEnum.Phoenix2, default);
        var (gone, stays) = (await _settings.EnsureShareToken(_user.Id, "Finals", MixEnum.Phoenix2, null, default),
            await _settings.EnsureShareToken(_user.Id, "Finals", MixEnum.Phoenix, null, default));

        await _settings.DeleteSettings(_user.Id, "finals", MixEnum.Phoenix2, default);
        await _settings.SavePreset(_user.Id, "Finals", PlanOf("level = S26"), MixEnum.Phoenix2, default);

        Assert.Equal(["Phoenix Finals level = S23", "Phoenix2 Finals level = S26"], await PresetsOf(_user.Id));
        Assert.Null(await Shared(gone));
        Assert.NotNull(await Shared(stays));
        Assert.NotEqual(gone, await _settings.EnsureShareToken(_user.Id, "Finals", MixEnum.Phoenix2, null, default));
    }

    [Fact]
    [Trait("Verifies", "PRESET-006")]
    public async Task APresetGetsItsLinkOnceAndKeepsIt()
    {
        await _settings.SavePreset(_user.Id, "Finals", Plan, MixEnum.Phoenix2, default);
        var first = Guid.NewGuid();

        Assert.Equal(first, await _settings.EnsureShareToken(_user.Id, "Finals", MixEnum.Phoenix2, first, default));
        Assert.Equal(first, await _settings.EnsureShareToken(_user.Id, "Finals", MixEnum.Phoenix2, Guid.NewGuid(), default));
        await _settings.SavePreset(_user.Id, "Finals", PlanOf("level = D26"), MixEnum.Phoenix2, default);

        Assert.Equal("level = D26", (await Shared(first))!.Plan!.Buckets[0].Filter);
        Assert.Equal(first, (await _settings.Handle(new GetRandomSettingsQuery(), default)).Single().LinkId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "PRESET-009")]
    public async Task ACopyHoldsWhatIsSharedAndKeepsItsOwnLink(bool hasAPlan)
    {
        var friend = Guid.NewGuid();
        await _settings.SavePreset(friend, "finals", PlanOf("level = S1"), MixEnum.Phoenix2, default);
        await _settings.SavePreset(friend, "Finals", PlanOf("level = S2"), MixEnum.Phoenix, default);
        var own = await _settings.EnsureShareToken(friend, "Finals", MixEnum.Phoenix2, null, default);
        await Save(20);
        if (hasAPlan) await _settings.SavePreset(_user.Id, "Finals", Plan, MixEnum.Phoenix2, default);
        var link = await _settings.EnsureShareToken(_user.Id, "Finals", MixEnum.Phoenix2, null, default);

        Assert.True(await _settings.CopyPreset(friend, link, default));
        await _settings.SavePreset(_user.Id, "Finals", PlanOf("level = S3"), MixEnum.Phoenix2, default);

        Assert.Equal(["Phoenix Finals level = S2", $"Phoenix2 finals {(hasAPlan ? "level = D24" : "level = S20")}"], await PresetsOf(friend));
        Assert.Equal(await JsonOf("Finals"), await JsonOf("finals", friend));
        Assert.Equal(own, await _settings.EnsureShareToken(friend, "Finals", MixEnum.Phoenix2, null, default));
        Assert.False(await _settings.CopyPreset(friend, Guid.NewGuid(), default));
    }

    [Fact]
    [Trait("Verifies", "PRESET-009")]
    public async Task WhoeverCopiesTheirOwnKeepsOne()
    {
        await _settings.SavePreset(_user.Id, "Finals", Plan, MixEnum.Phoenix2, default);
        var link = await _settings.EnsureShareToken(_user.Id, "Finals", MixEnum.Phoenix2, null, default);

        Assert.True(await _settings.CopyPreset(_user.Id, link, default));

        Assert.Equal(["Phoenix2 Finals level = D24"], await PresetsOf(_user.Id));
        Assert.NotNull(await Shared(link));
    }

    [Fact]
    [Trait("Verifies", "PRESET-001")]
    public async Task TodaysPageSavesOverTheOneOnItsMixOrTheOnlyOneOfThatName()
    {
        await Save(20);
        await SaveOnTodaysPage(MixEnum.Rise);
        Assert.Equal(["Rise Finals level = S21"], await PresetsOf(_user.Id));

        await _settings.SavePreset(_user.Id, "Finals", Plan, MixEnum.Phoenix2, default);
        await SaveOnTodaysPage(MixEnum.Phoenix);
        Assert.Equal(["Phoenix Finals level = S21", "Phoenix2 Finals level = D24", "Rise Finals level = S21"], await PresetsOf(_user.Id));

        await SaveOnTodaysPage(MixEnum.Phoenix2);
        Assert.Equal(["Phoenix Finals level = S21", "Phoenix2 Finals level = S21", "Rise Finals level = S21"], await PresetsOf(_user.Id));
    }

    private static DrawPlan PlanOf(string filter) => DrawPlan.From([DrawBucket.From(1, 4, filter)]);

    private Task<SavedRandomizerSettings?> Shared(Guid link) => _settings.Handle(new GetSharedSettingsQuery(link), default);

    private Task SaveOnTodaysPage(MixEnum mix)
    {
        var settings = new RandomSettings();
        settings.LevelWeights[21] = 1;
        return _settings.SaveSettings(_user.Id, "Finals", settings, mix, default);
    }

    private async Task<string[]> PresetsOf(Guid player)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var presets = await database.Set<UserRandomSettingsEntity>().Where(p => p.UserId == player).OrderBy(p => p.Mix).ToArrayAsync();
        return presets.Select(preset =>
        {
            var plan = PlanJson.Read(preset.Plan) ?? OldSettings.ToPlan(JsonSerializer.Deserialize<RandomSettings>(preset.Json)!);
            return $"{preset.Mix} {preset.Name} {plan.Buckets[0].Filter}";
        }).ToArray();
    }

    private async Task<string[]> PlansRead()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var token = (await database.Set<UserRandomSettingsEntity>().SingleAsync()).ShareToken!.Value;
        SavedRandomizerSettings[] read =
        [
            (await _settings.Handle(new GetRandomSettingsQuery(), default)).Single(),
            (await _settings.Handle(new GetTournamentRandomSettingsQuery(_tournament), default)).Single(),
            (await _settings.Handle(new GetSharedSettingsQuery(token), default))!
        ];
        return read.Select(preset => preset.Plan is { } plan ? $"{plan.Buckets[0].Cards} {plan.Buckets[0].Filter}" : "waits")
            .ToArray();
    }

    private async Task Save(int level)
    {
        var settings = new RandomSettings();
        settings.LevelWeights[level] = 1;
        await _settings.SaveSettings(_user.Id, "Finals", settings, MixEnum.Phoenix2, default);
        await _settings.SaveTournamentSettings(_tournament, "Finals", settings, MixEnum.Phoenix2, default);
        await _settings.EnsureShareToken(_user.Id, "Finals", MixEnum.Phoenix2, null, default);
    }

    private async Task SetPlan(string plan)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.Set<UserRandomSettingsEntity>().ExecuteUpdateAsync(set => set.SetProperty(p => p.Plan, plan));
        await database.Set<TournamentRandomSettingsEntity>().ExecuteUpdateAsync(set => set.SetProperty(p => p.Plan, plan));
    }

    private async Task<string> JsonOf(string name, Guid? player = null)
    {
        var owner = player ?? _user.Id;
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Set<UserRandomSettingsEntity>().SingleAsync(p => p.UserId == owner && p.Mix == nameof(MixEnum.Phoenix2) && p.Name == name)).Json;
    }
}
