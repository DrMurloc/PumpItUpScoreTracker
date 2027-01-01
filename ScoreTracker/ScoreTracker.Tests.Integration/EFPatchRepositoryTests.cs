using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;
using Microsoft.Extensions.Caching.Memory;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFPatchRepositoryTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private static readonly DateOnly Day = new(2027, 1, 27);

    private static readonly DateTimeOffset Now = new(2027, 1, 28, 9, 0, 0, TimeSpan.Zero);

    private EFPatchRepository Patches => new(fixture.DbContextFactory);

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static KeptSong Song(int place, string name, KeptState state) => new(place, new PatchSongRecord(name, PatchStanding.New, [], state == KeptState.Waits ? [new NotWritten("No room for it.")] : []), state == KeptState.IsIn);

    private static string[] Said(IReadOnlyList<KeptPatch> patches) => patches.Select(patch => $"{patch.Version} {patch.Day:yyyy-MM-dd}: {string.Join(", ", patch.Songs.Select(song => $"{song.Place} {song.Song.Name} {song.State}"))}; {patch.Loose.Count}").ToArray();

    [Fact]
    [Trait("Verifies", "PATCH-008")]
    [Trait("Verifies", "PATCH-010")]
    public async Task TheNextUpdateTakesThePlaceOfWhatIsInAndOfNothingThatWaits()
    {
        await Patches.Keep(new KeptPatch("1.05.0", Day, [new SongsMissing(3, 2)], [Song(1, "Skyfall", KeptState.Ready), Song(2, "Starfall", KeptState.Waits), Song(3, "Moonfall", KeptState.Ready)]), CancellationToken.None);
        await Patches.Keep("1.05.0", Song(1, "Skyfall", KeptState.IsIn), CancellationToken.None);
        Assert.Equal(["1.05.0 2027-01-27: 1 Skyfall IsIn, 2 Starfall Waits, 3 Moonfall Ready; 1"], Said(await Patches.GetAll(CancellationToken.None)));

        await Patches.Keep(new KeptPatch("1.10.0", Day.AddDays(30), [], [Song(1, "Sunfall", KeptState.IsIn), Song(2, "Rainfall", KeptState.IsIn)]), CancellationToken.None);
        await Patches.Keep(new KeptPatch("1.10.0", Day.AddDays(30), [], [Song(1, "Sunfall", KeptState.IsIn)]), CancellationToken.None);

        Assert.Equal(["1.10.0 2027-02-26: 1 Sunfall IsIn; 0", "1.05.0 2027-01-27: 2 Starfall Waits, 3 Moonfall Ready; 0"], Said(await Patches.GetAll(CancellationToken.None)));
    }

    [Fact]
    [Trait("Verifies", "PATCH-011")]
    public async Task AnUpdateIsAskedAboutOnceAlsoWhenItIsGatheredAgainOrTwoAskAtOnce()
    {
        await Patches.Keep(new KeptPatch("1.05.0", Day, [], []), CancellationToken.None);

        var asked = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Patches.MayAsk("1.05.0", Now, CancellationToken.None)));
        await Patches.Keep(new KeptPatch("1.05.0", Day, [], [Song(1, "Skyfall", KeptState.Ready)]), CancellationToken.None);

        Assert.Single(asked, may => may);
        Assert.False(await Patches.MayAsk("1.05.0", Now, CancellationToken.None));
        Assert.False(await Patches.MayAsk("1.06.0", Now, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-005")]
    public async Task WhatWaitsOnChartsIsReadWithOneStatement()
    {
        var chart = await new TestDataSeeder(fixture.DbContextFactory).SeedChartAsync();
        var aliases = new EFExternalChartAliasRepository(fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
        await aliases.SaveAliases("PiuCenter", [new ExternalChartAlias("Bound_S20", chart, ExternalAliasStatus.Auto, Now), new ExternalChartAlias("Nobody_S1", null, ExternalAliasStatus.Auto, Now), new ExternalChartAlias("Nobody_S2", null, ExternalAliasStatus.NotFound, Now)]);
        await aliases.SaveAliases("Elsewhere", [new ExternalChartAlias("elsewhere", null, ExternalAliasStatus.Auto, Now)]);
        var watch = new ReadWatch();
        var patches = new EFPatchRepository(watch.On(fixture));
        Assert.Equal((2, 0), (await patches.GetUpkeep("PiuCenter", CancellationToken.None)) is var (names, none) ? (names, none.Count) : default);
        await Patches.Keep(new KeptPatch("1.05.0", Day, [], [Song(1, "Skyfall", KeptState.IsIn), Song(2, "Starfall", KeptState.Waits), Song(3, "Moonfall", KeptState.Ready)]), CancellationToken.None);
        watch.Reads.Clear();

        var (waiting, left) = await patches.GetUpkeep("PiuCenter", CancellationToken.None);

        Assert.Equal((2, "1.05.0 Starfall Waits, 1.05.0 Moonfall Ready"), (waiting, string.Join(", ", left.Select(each => $"{each.Version} {each.Song.Song.Name} {each.Song.State}"))));
        Assert.Single(watch.Reads);
    }
}
