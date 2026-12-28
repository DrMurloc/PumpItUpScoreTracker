using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Queries;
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
        await _settings.EnsureShareToken(_user.Id, "Finals", default);
    }

    private async Task SetPlan(string plan)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.Set<UserRandomSettingsEntity>().ExecuteUpdateAsync(set => set.SetProperty(p => p.Plan, plan));
        await database.Set<TournamentRandomSettingsEntity>().ExecuteUpdateAsync(set => set.SetProperty(p => p.Plan, plan));
    }

    private async Task<string> JsonOf(string name)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Set<UserRandomSettingsEntity>().SingleAsync(p => p.Name == name)).Json;
    }
}
