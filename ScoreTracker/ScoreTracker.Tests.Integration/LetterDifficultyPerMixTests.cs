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
    private const string After = "20270102140140_LetterDifficultyPerMix";

    private static readonly Guid OnBoth = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OnPhoenix = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid OnPhoenix2 = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid OnXxAndPhoenix = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid OnNeitherAnyMore = Guid.Parse("55555555-5555-5555-5555-555555555555");

    private static readonly Dictionary<Guid, string> Names = new()
    {
        [OnBoth] = "both", [OnPhoenix] = "Phoenix", [OnPhoenix2] = "Phoenix 2", [OnXxAndPhoenix] = "XX and Phoenix",
        [OnNeitherAnyMore] = "neither"
    };

    [Fact]
    public async Task EveryChartKeepsItsNumbersOnEachOfItsTwoMixesAndOnceOnTheWayBack()
    {
        var factory = await fixture.CreateMigratedDatabaseAsync(Before);
        await using var database = await factory.CreateDbContextAsync();
        await Run("INSERT INTO scores.Song (Id, Name, ImagePath) VALUES ('99999999-9999-9999-9999-999999999999', 'Bee', 'https://example.invalid/bee.png')");
        await Place(OnBoth, 10, MixEnum.Phoenix, MixEnum.Phoenix, MixEnum.Phoenix2);
        await Place(OnPhoenix, 20, MixEnum.Phoenix);
        await Place(OnPhoenix2, 30, MixEnum.Phoenix2);
        await Place(OnXxAndPhoenix, 40, MixEnum.XX, MixEnum.Phoenix);
        await Place(OnNeitherAnyMore, 50, MixEnum.XX);

        await database.Database.MigrateAsync(After);

        Assert.Equal(
        [
            "Phoenix 2 on Phoenix 2: AA 30 1.5", "Phoenix 2 on Phoenix 2: SSSPlus 31 2.5",
            "Phoenix on Phoenix: AA 20 1.5", "Phoenix on Phoenix: SSSPlus 21 2.5",
            "XX and Phoenix on Phoenix: AA 40 1.5", "XX and Phoenix on Phoenix: SSSPlus 41 2.5",
            "both on Phoenix 2: AA 10 1.5", "both on Phoenix 2: SSSPlus 11 2.5",
            "both on Phoenix: AA 10 1.5", "both on Phoenix: SSSPlus 11 2.5"
        ], await Rows("MixId"));
        await Assert.ThrowsAsync<SqlException>(() => Run(
            $"INSERT INTO scores.ChartLetterDifficulty (ChartId, MixId, LetterGrade, Percentile, WeightedSum) VALUES ('{OnBoth}', '{MixIds.Phoenix}', 'AA', 0, 0)"));

        await Run($"UPDATE scores.ChartLetterDifficulty SET Percentile = Percentile + 5 WHERE MixId = '{MixIds.Phoenix2}'");
        await database.Database.MigrateAsync(Before);

        Assert.Equal(
        [
            "Phoenix 2: AA 35 1.5", "Phoenix 2: SSSPlus 36 2.5", "Phoenix: AA 20 1.5", "Phoenix: SSSPlus 21 2.5",
            "XX and Phoenix: AA 40 1.5", "XX and Phoenix: SSSPlus 41 2.5", "both: AA 15 1.5", "both: SSSPlus 16 2.5"
        ], await Rows("NULL"));
        await Assert.ThrowsAsync<SqlException>(() => Run(
            $"INSERT INTO scores.ChartLetterDifficulty (ChartId, LetterGrade, Percentile, WeightedSum) VALUES ('{OnBoth}', 'AA', 0, 0)"));

        Task<int> Run(string sql) => database.Database.ExecuteSqlRawAsync(sql);

        async Task Place(Guid chart, int percentile, params MixEnum[] mixes)
        {
            await Run($"INSERT INTO scores.Chart (Id, SongId, Type, Level) VALUES ('{chart}', '99999999-9999-9999-9999-999999999999', 'Single', 20)");
            foreach (var mix in mixes)
                await Run($"INSERT INTO scores.ChartMix (Id, ChartId, MixId, Level) VALUES (NEWID(), '{chart}', '{MixIds.For(mix)}', 20)");
            await Run($"INSERT INTO scores.ChartLetterDifficulty (ChartId, LetterGrade, Percentile, WeightedSum) VALUES ('{chart}', 'AA', {percentile}, 1.5), ('{chart}', 'SSSPlus', {percentile + 1}, 2.5)");
        }

        async Task<string[]> Rows(string mixColumn)
        {
            var rows = await database.Database.SqlQueryRaw<Row>(
                    $"SELECT ChartId, CAST({mixColumn} AS uniqueidentifier) AS MixId, LetterGrade, Percentile, WeightedSum FROM scores.ChartLetterDifficulty")
                .ToArrayAsync();
            return rows.Select(row => FormattableString.Invariant(
                    $"{Names[row.ChartId]}{(row.MixId is { } mix ? $" on {MixIds.ToEnum(mix).GetName()}" : "")}: {row.LetterGrade} {row.Percentile} {row.WeightedSum}"))
                .Order(StringComparer.Ordinal).ToArray();
        }
    }

    private sealed record Row(Guid ChartId, Guid? MixId, string LetterGrade, double Percentile, double WeightedSum);
}
