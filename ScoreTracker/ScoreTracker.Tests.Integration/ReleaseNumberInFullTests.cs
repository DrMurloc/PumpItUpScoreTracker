using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class ReleaseNumberInFullTests(SqlServerFixture fixture)
{
    private const string Before = "20270102145049_LetterDifficultyPerMix";
    private const string After = "20270102152851_ReleaseNumberInFull";

    private static readonly string[] AsTheyWereKept =
    [
        "1 crux_peakiness -122.5260", "1 data_version -122.5260", "1 nps 12.5000", "2 data_version 50726.0000",
        "3 data_version 99999.0000", "4 data_version -100.0000", "5 data_version -999.9990"
    ];

    private static readonly string[] InFull =
    [
        "1 crux_peakiness -122.5260", "1 data_version 122526.0000", "1 nps 12.5000", "2 data_version 50726.0000",
        "3 data_version 99999.0000", "4 data_version 100000.0000", "5 data_version 999999.0000"
    ];

    private static readonly string[] WrittenLater = ["6 crux_peakiness -1.5000", "6 data_version 10927.0000"];

    [Fact]
    public async Task EveryNumberOfAReleaseBecomesItselfAndTheBuildBeforeCanOnlyWriteTheOnesThatFitIt()
    {
        var factory = await fixture.CreateMigratedDatabaseAsync(Before);
        await using var database = await factory.CreateDbContextAsync();
        foreach (var row in AsTheyWereKept.Select(row => row.Split(' '))) await Write(row[0], row[1], row[2]);

        await database.Database.MigrateAsync(After);

        Assert.Equal(InFull, await Rows());
        await Assert.ThrowsAsync<SqlException>(() => Write("6", "data_version", "-122.5260"));
        await Write("6", "data_version", "10927");
        await Write("6", "crux_peakiness", "-1.5");
        Assert.Equal(InFull.Concat(WrittenLater), await Rows());

        await database.Database.MigrateAsync(Before);

        Assert.Equal(AsTheyWereKept.Concat(WrittenLater), await Rows());

        Task<int> Write(string chart, string metric, string value) => database.Database.ExecuteSqlRawAsync(
            $"INSERT INTO scores.ChartSkillMetric (ChartId, Source, MetricName, Value) VALUES ('{chart}1111111-1111-1111-1111-111111111111', 'PiuCenter', '{metric}', CAST({value} AS decimal(9,4)))");

        Task<string[]> Rows() => database.Database.SqlQueryRaw<string>(
            "SELECT CONCAT(LEFT(ChartId, 1), ' ', MetricName, ' ', Value) AS [Value] FROM scores.ChartSkillMetric").OrderBy(row => row).ToArrayAsync();
    }
}
