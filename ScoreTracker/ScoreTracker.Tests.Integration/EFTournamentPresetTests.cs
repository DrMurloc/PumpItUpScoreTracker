using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Domain.Exceptions;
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
public sealed class EFTournamentPresetTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Friday = new(2026, 12, 25, 22, 0, 0, TimeSpan.Zero);

    private static readonly DrawPlan Five = DrawPlan.From([DrawBucket.From(1, 5, "level = S20")]);
    private static readonly DrawPlan Seven = DrawPlan.From([DrawBucket.From(1, 7, "level = S21")]);

    private readonly SqlServerFixture _fixture;
    private readonly EFRandomizerRepository _presets;
    private readonly Guid _tournament = Guid.NewGuid();

    public EFTournamentPresetTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _presets = new EFRandomizerRepository(fixture.DbContextFactory, Options.Create(new JsonSerializerOptions()), Mock.Of<ICurrentUserAccessor>());
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    public async Task ANameWaitsForItsDrawAndTheSecondOneFindsTheFirst()
    {
        await _presets.AddTournamentPreset(_tournament, "Pools", MixEnum.Phoenix2, null, default);
        await _presets.AddTournamentPreset(_tournament, "pOOLS", MixEnum.Phoenix, Five, default);
        await _presets.AddTournamentPreset(_tournament, "Warm-up", MixEnum.Phoenix, Five, default);
        await _presets.AddTournamentPreset(Guid.NewGuid(), "Finals", MixEnum.Phoenix2, null, default);

        Assert.Equal(["Pools Phoenix2 waits", "Warm-up Phoenix 5 level = S20"], await Read());
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var row = await database.Set<TournamentRandomSettingsEntity>().SingleAsync(preset => preset.Name == "Pools");
        Assert.Equal("{}", row.Json);
        Assert.Equal(0, JsonDocument.Parse(row.Plan!).RootElement.GetProperty("Buckets").GetArrayLength());
    }

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    [Trait("Verifies", "TDRAW-016")]
    public async Task ATournamentWithThirtyPresetsTakesNoOtherAndKeepsThemAll()
    {
        for (var number = 1; number <= 30; number++) await _presets.AddTournamentPreset(_tournament, $"Round {number}", MixEnum.Phoenix2, null, default);

        var refusals = new[]
        {
            await Assert.ThrowsAsync<RandomizerException>(() => _presets.AddTournamentPreset(_tournament, "Round 31", MixEnum.Phoenix2, Five, default)),
            await Assert.ThrowsAsync<RandomizerException>(() => _presets.SaveTournamentPreset(_tournament, "Round 31", Five, MixEnum.Phoenix2, default))
        };
        await _presets.AddTournamentPreset(_tournament, "round 30", MixEnum.Phoenix2, null, default);
        Assert.True(await _presets.SaveTournamentPreset(_tournament, "ROUND 30", Seven, MixEnum.Phoenix2, default));

        Assert.All(refusals, refusal => Assert.Equal("A tournament has 30 presets at most.", refusal.Message));
        var kept = await Read();
        Assert.Equal((30, "Round 30 Phoenix2 7 level = S21"), (kept.Length, kept[^1]));
        await _presets.AddTournamentPreset(Guid.NewGuid(), "Round 31", MixEnum.Phoenix2, null, default);
        await _presets.DeleteTournamentSettings(_tournament, "Round 1", default);
        await _presets.AddTournamentPreset(_tournament, "Round 31", MixEnum.Phoenix2, null, default);
        Assert.Equal("Round 31 Phoenix2 waits", (await Read())[^1]);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    public async Task ManyWhoAddOneNameAtTheSameMomentMakeOnePreset()
    {
        const int phones = 8;
        using var together = new Barrier(phones);

        await Task.WhenAll(Enumerable.Range(0, phones).Select(i => Task.Factory.StartNew(() =>
        {
            together.SignalAndWait();
            return i % 2 == 0 ? _presets.AddTournamentPreset(_tournament, "Pools", MixEnum.Phoenix2, null, default) : _presets.SaveTournamentPreset(_tournament, "pools", Five, MixEnum.Phoenix2, default);
        }, TaskCreationOptions.LongRunning).Unwrap()));

        Assert.Equal("Pools Phoenix2 5 level = S20", Assert.Single(await Read()), ignoreCase: true);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    [Trait("Verifies", "TDRAW-031")]
    [Trait("Verifies", "DRAWPLAN-012")]
    public async Task ASaveWritesThePlanBesideTheOldSettingsAndSaysWhetherTheNameWasThere()
    {
        var old = new RandomSettings { Count = 5 };
        old.LevelWeights[16] = 1;
        await _presets.SaveTournamentSettings(_tournament, "Warmup", old, MixEnum.Phoenix, default);
        var json = await JsonOf("Warmup");
        await _presets.AddTournamentPreset(_tournament, "Pools", MixEnum.Phoenix2, null, default);

        Assert.True(await _presets.SaveTournamentPreset(_tournament, "WARMUP", Seven, MixEnum.Phoenix2, default));
        Assert.True(await _presets.SaveTournamentPreset(_tournament, "Pools", Five, MixEnum.Phoenix2, default));
        Assert.False(await _presets.SaveTournamentPreset(_tournament, "Finals", Five, MixEnum.Rise, default));

        Assert.Equal(["Warmup Phoenix2 7 level = S21", "Pools Phoenix2 5 level = S20", "Finals Rise 5 level = S20"], await Read());
        Assert.Equal(json, await JsonOf("Warmup"));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-031")]
    public async Task ANewNameIsRefusedWhereAnotherPresetHasItAndNothingElseChanges()
    {
        foreach (var name in new[] { "Pools", "Top 16" }) await _presets.AddTournamentPreset(_tournament, name, MixEnum.Phoenix2, Five, default);

        Assert.False(await _presets.RenameTournamentPreset(_tournament, "Pools", "top 16", default));
        Assert.Equal(["Pools Phoenix2 5 level = S20", "Top 16 Phoenix2 5 level = S20"], await Read());

        Assert.True(await _presets.RenameTournamentPreset(_tournament, "pools", "POOLS", default));
        Assert.True(await _presets.RenameTournamentPreset(_tournament, "Top 16", "準決勝", default));
        Assert.True(await _presets.RenameTournamentPreset(_tournament, "Gone", "Finals", default));
        Assert.Equal(["POOLS Phoenix2 5 level = S20", "準決勝 Phoenix2 5 level = S20"], await Read());
    }

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    public async Task DeletingAPresetLeavesOneThatOnlySqlServerTakesForTheSameName()
    {
        foreach (var name in new[] { "プール", "ぷーる", "Pools" }) await _presets.AddTournamentPreset(_tournament, name, MixEnum.Phoenix2, null, default);
        Assert.Equal(3, (await Read()).Length);

        await _presets.DeleteTournamentSettings(_tournament, "プール", default);
        await _presets.DeleteTournamentSettings(_tournament, "pools", default);

        Assert.Equal(["ぷーる Phoenix2 waits"], await Read());
    }

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    public async Task AMatchKeepsItsCardsItsNameAndItsPlanWhateverBecomesOfItsPreset()
    {
        var draws = new EFDrawRepository(_fixture.DbContextFactory, Mock.Of<IDateTimeOffsetAccessor>(clock => clock.Now == Friday));
        await _presets.SaveTournamentPreset(_tournament, "Pools", Five, MixEnum.Phoenix2, default);
        var cards = Enumerable.Range(0, 5).Select(_ => new OpenCard(Guid.NewGuid(), Guid.NewGuid(), Five.Buckets[0])).ToArray();
        var match = await draws.DrawMatch(_tournament, new OpenDraw(MixEnum.Phoenix2, Five, cards), NamesOfDraws.NumberedFor("Pools"), "Pool A", default);

        await _presets.SaveTournamentPreset(_tournament, "Pools", Seven, MixEnum.Phoenix, default);
        await _presets.RenameTournamentPreset(_tournament, "Pools", "Finals", default);
        await _presets.DeleteTournamentSettings(_tournament, "Finals", default);

        var kept = (await draws.GetDraw(match.Id, default))!;
        Assert.Empty(await Read());
        Assert.Equal(("Pools #1", "Pool A", MixEnum.Phoenix2, Five), (kept.Name, kept.WhosPlaying, kept.Mix, kept.Plan));
        Assert.Equal(match.Cards, kept.Cards);
    }

    [Fact]
    [Trait("Verifies", "TOURN-010")]
    [Trait("Verifies", "TOURN-011")]
    public async Task TheActiveMatchesOfSeveralTournamentsAreCountedInOneStatement()
    {
        var (now, reads) = (Friday, new ReadWatch());
        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(() => now);
        var draws = new EFDrawRepository(reads.On(_fixture), clock.Object);
        var (busy, quiet, over, empty) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Task<DrawDto> Draw(Guid tournament) => draws.DrawMatch(tournament, new OpenDraw(MixEnum.Phoenix2, Five, [new OpenCard(Guid.NewGuid(), Guid.NewGuid(), Five.Buckets[0])]), NamesOfDraws.NumberedFor("Pools"), null, default);

        await Draw(over);
        await Draw(quiet);
        now = Friday.AddHours(20);
        await draws.EndMatch((await Draw(quiet)).Id, default);
        await Draw(quiet);
        now = Friday.AddHours(23);
        await Draw(busy);
        now = Friday.AddHours(24);
        await Draw(busy);
        await Draw(Guid.NewGuid());
        await draws.Handle(new GetTournamentDrawsQuery(over), default);
        reads.Reads.Clear();

        var active = await draws.Handle(new GetActiveMatchesQuery([over, quiet, busy, empty]), default);

        Assert.Single(reads.Reads);
        Assert.Equal(new[] { new ActiveMatches(quiet, 1, Friday.AddHours(20)), new ActiveMatches(busy, 2, Friday.AddHours(24)) }, active.OrderBy(one => one.LastChange));
    }

    private async Task<string[]> Read() => (await _presets.Handle(new GetTournamentRandomSettingsQuery(_tournament), default))
        .Select(preset => $"{preset.SettingsName} {preset.Mix} {(preset.Plan is { } plan ? $"{plan.Buckets[0].Cards} {plan.Buckets[0].Filter}" : "waits")}").ToArray();

    private async Task<string> JsonOf(string name)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Set<TournamentRandomSettingsEntity>().SingleAsync(preset => preset.Name == name)).Json;
    }
}
