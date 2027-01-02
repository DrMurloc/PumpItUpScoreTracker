using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class LetterDifficultyPerMixTests(SqlServerFixture fixture)
{
    private const string Before = "20270101133701_StepChartRelease";
    private const string After = "20270102145049_LetterDifficultyPerMix";

    private static readonly Guid OnBoth = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OnPhoenix = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid OnPhoenix2 = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid OnXxAndPhoenix = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid OnNeitherAnyMore = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid AddedLater = Guid.Parse("66666666-6666-6666-6666-666666666666");

    private static readonly Dictionary<Guid, string> Names = new()
    {
        [OnBoth] = "both", [OnPhoenix] = "Phoenix", [OnPhoenix2] = "Phoenix 2", [OnXxAndPhoenix] = "XX and Phoenix"
    };

    private static readonly string[] OnEachOfTheTwoMixes =
    [
        "Phoenix 2 on Phoenix 2: AA 30 1.5", "Phoenix 2 on Phoenix 2: SSSPlus 31 2.5",
        "Phoenix on Phoenix: AA 20 1.5", "Phoenix on Phoenix: SSSPlus 21 2.5",
        "XX and Phoenix on Phoenix: AA 40 1.5", "XX and Phoenix on Phoenix: SSSPlus 41 2.5",
        "both on Phoenix 2: AA 10 1.5", "both on Phoenix 2: SSSPlus 11 2.5",
        "both on Phoenix: AA 10 1.5", "both on Phoenix: SSSPlus 11 2.5"
    ];

    [Fact]
    public async Task EveryChartKeepsItsNumbersOnEachOfItsTwoMixesAndTheBuildBeforeKeepsWorkingOnItsOwnTable()
    {
        var factory = await fixture.CreateMigratedDatabaseAsync(Before);
        await using var database = await factory.CreateDbContextAsync();
        await Run("INSERT INTO scores.Song (Id, Name, ImagePath) VALUES ('99999999-9999-9999-9999-999999999999', 'Bee', 'https://example.invalid/bee.png')");
        await Place(OnBoth, 10, MixEnum.Phoenix, MixEnum.Phoenix, MixEnum.Phoenix2);
        await Place(OnPhoenix, 20, MixEnum.Phoenix);
        await Place(OnPhoenix2, 30, MixEnum.Phoenix2);
        await Place(OnXxAndPhoenix, 40, MixEnum.XX, MixEnum.Phoenix);
        await Place(OnNeitherAnyMore, 50, MixEnum.XX);
        var before = await TheOldTable();

        await database.Database.MigrateAsync(After);

        Assert.Equal(OnEachOfTheTwoMixes, await TheNewTable());
        await Assert.ThrowsAsync<SqlException>(() => Run(
            $"INSERT INTO scores.ChartMixLetterDifficulty (ChartId, MixId, LetterGrade, Percentile, WeightedSum) VALUES ('{OnBoth}', '{MixIds.Phoenix}', 'AA', 0, 0)"));
        Assert.Equal(before, await TheOldTable());

        var read = await database.Database.SqlQueryRaw<OldRow>(
            $"SELECT Id, LetterGrade, Percentile FROM scores.ChartLetterDifficulty WHERE ChartId = '{OnBoth}'").ToArrayAsync();
        Assert.Equal([("AA", 10), ("SSSPlus", 11)], read.Select(row => (row.LetterGrade, row.Percentile)).Order());
        Assert.Equal(1, await Run($"UPDATE scores.ChartLetterDifficulty SET Percentile = 77, WeightedSum = 7 WHERE Id = {read[0].Id}"));
        Assert.Equal(1, await Run(OldInsert(AddedLater)));
        await Assert.ThrowsAsync<SqlException>(() => Run(OldInsert(AddedLater)));
        Assert.Equal(OnEachOfTheTwoMixes, await TheNewTable());

        var written = await TheOldTable();
        await database.Database.MigrateAsync(Before);

        Assert.Equal(written, await TheOldTable());
        Assert.Equal(0, await One<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE name = 'ChartMixLetterDifficulty'"));

        Task<int> Run(string sql) => database.Database.ExecuteSqlRawAsync(sql);

        async Task<T> One<T>(string sql) => Assert.Single(await database.Database.SqlQueryRaw<T>(sql).ToArrayAsync());

        Task<string> TheOldTable() => One<string>("SELECT (SELECT * FROM scores.ChartLetterDifficulty ORDER BY Id FOR JSON PATH) AS [Value]");

        string OldInsert(Guid chart) =>
            $"INSERT INTO scores.ChartLetterDifficulty (ChartId, LetterGrade, Percentile, WeightedSum) VALUES ('{chart}', 'AA', 5, 0.5)";

        async Task Place(Guid chart, int percentile, params MixEnum[] mixes)
        {
            await Run($"INSERT INTO scores.Chart (Id, SongId, Type, Level) VALUES ('{chart}', '99999999-9999-9999-9999-999999999999', 'Single', 20)");
            foreach (var mix in mixes)
                await Run($"INSERT INTO scores.ChartMix (Id, ChartId, MixId, Level) VALUES (NEWID(), '{chart}', '{MixIds.For(mix)}', 20)");
            await Run($"INSERT INTO scores.ChartLetterDifficulty (ChartId, LetterGrade, Percentile, WeightedSum) VALUES ('{chart}', 'AA', {percentile}, 1.5), ('{chart}', 'SSSPlus', {percentile + 1}, 2.5)");
        }

        async Task<string[]> TheNewTable()
        {
            var rows = await database.Database.SqlQueryRaw<NewRow>(
                "SELECT ChartId, MixId, LetterGrade, Percentile, WeightedSum FROM scores.ChartMixLetterDifficulty").ToArrayAsync();
            return rows.Select(row => FormattableString.Invariant(
                    $"{Names[row.ChartId]} on {MixIds.ToEnum(row.MixId).GetName()}: {row.LetterGrade} {row.Percentile} {row.WeightedSum}"))
                .Order(StringComparer.Ordinal).ToArray();
        }
    }

    private sealed record OldRow(int Id, string LetterGrade, double Percentile);

    private sealed record NewRow(Guid ChartId, Guid MixId, string LetterGrade, double Percentile, double WeightedSum);
}
