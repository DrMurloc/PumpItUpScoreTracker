using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Data.DevTooling;

internal sealed class DevCatalogWriter : IDevCatalogWriter
{
    private const string Schema = "scores";
    private const string MixIdColumn = "MixId";

    private static readonly string[] ClearOrder =
    {
        "PhoenixRecord", "SavedChart", "ChartScoringLevel", "TierListEntry", "ChartMix", "Chart", "SongMix", "Song", "MixVersion"
    };

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public DevCatalogWriter(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task ReplaceCatalog(DevCatalogSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var connection = (SqlConnection)database.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = connection.BeginTransaction();

        foreach (var table in ClearOrder)
            await Execute(connection, transaction, $"DELETE FROM [{Schema}].[{table}]", cancellationToken);

        var songIds = snapshot.Songs.ToDictionary(s => s.Name, _ => Guid.NewGuid(), StringComparer.Ordinal);

        var versionRows = snapshot.MixVersions ?? Array.Empty<DevMixVersionRow>();
        var versionIds = versionRows.ToDictionary(v => (v.Mix, v.Name), _ => Guid.NewGuid());
        await Insert(connection, transaction, "MixVersion", versionRows, (row, v) =>
        {
            row["Id"] = versionIds[(v.Mix, v.Name)];
            row[MixIdColumn] = MixIds.For(v.Mix);
            row["Name"] = v.Name;
            row["ReleaseDate"] = v.ReleaseDate is { } released ? released.ToDateTime(TimeOnly.MinValue) : DBNull.Value;
            row["SortOrder"] = v.SortOrder;
        }, cancellationToken);

        await Insert(connection, transaction, "Song", snapshot.Songs, (row, s) =>
        {
            row["Id"] = songIds[s.Name];
            row["Name"] = s.Name;
            row["Type"] = s.Type;
            row["Artist"] = s.Artist;
            row["Duration"] = TimeSpan.FromSeconds(s.DurationSeconds).Ticks;
            row["ImagePath"] = s.ImageUrl;
            row["MinBpm"] = (object?)s.MinBpm ?? DBNull.Value;
            row["MaxBpm"] = (object?)s.MaxBpm ?? DBNull.Value;
        }, cancellationToken);

        var charts = snapshot.Charts
            .GroupBy(c => c.ChartId)
            .Select(g => g.OrderBy(c => c.Mix == c.OriginalMix ? 0 : 1).First())
            .Where(c => songIds.ContainsKey(c.SongName))
            .ToArray();

        await Insert(connection, transaction, "Chart", charts, (row, c) =>
        {
            row["Id"] = c.ChartId;
            row["SongId"] = songIds[c.SongName];
            row["Level"] = c.Level;
            row["Type"] = c.Type;
            row["StepArtist"] = (object?)c.StepArtist ?? DBNull.Value;
            row["OriginalMixId"] = MixIds.For(c.OriginalMix);
            row["PlayerCount"] = c.PlayerCount;
        }, cancellationToken);

        var known = charts.Select(c => c.ChartId).ToHashSet();
        await Insert(connection, transaction, "ChartMix",
            snapshot.Charts.Where(c => known.Contains(c.ChartId)), (row, c) =>
            {
                row["Id"] = Guid.NewGuid();
                row["ChartId"] = c.ChartId;
                row[MixIdColumn] = MixIds.For(c.Mix);
                row["Level"] = c.Level;
                row["NoteCount"] = (object?)c.NoteCount ?? DBNull.Value;
                row["LegacySlot"] = (object?)c.LegacySlot ?? DBNull.Value;
                row["IsGhost"] = c.IsGhost;
                row["AddedInVersionId"] = c.Version != null && versionIds.TryGetValue((c.Mix, c.Version), out var versionId)
                    ? versionId
                    : DBNull.Value;
            }, cancellationToken);

        var songMixes = snapshot.Charts
            .Where(c => known.Contains(c.ChartId) && c.Channel != null)
            .GroupBy(c => (c.Mix, c.SongName))
            .Select(g => (g.Key.Mix, g.Key.SongName, g.First().Channel!))
            .ToArray();
        await Insert(connection, transaction, "SongMix", songMixes, (row, s) =>
        {
            row["SongId"] = songIds[s.SongName];
            row[MixIdColumn] = MixIds.For(s.Mix);
            row["Channel"] = s.Item3;
        }, cancellationToken);

        await Insert(connection, transaction, "TierListEntry",
            snapshot.TierListEntries.Where(t => known.Contains(t.ChartId)), (row, t) =>
            {
                row["Id"] = Guid.NewGuid();
                row["TierListName"] = t.ListName;
                row["ChartId"] = t.ChartId;
                row[MixIdColumn] = MixIds.For(t.Mix);
                row["Category"] = t.Category;
                row["Order"] = t.Order;
            }, cancellationToken);

        await Insert(connection, transaction, "ChartScoringLevel",
            snapshot.ScoringLevels.Where(s => known.Contains(s.ChartId)), (row, s) =>
            {
                row["Id"] = Guid.NewGuid();
                row["ChartId"] = s.ChartId;
                row[MixIdColumn] = MixIds.For(s.Mix);
                row["ScoringLevel"] = s.ScoringLevel;
            }, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ReplaceUserScores(Guid localUserId, IReadOnlyList<DevScoreRow> scores,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var connection = (SqlConnection)database.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = connection.BeginTransaction();

        await Execute(connection, transaction,
            $"DELETE FROM [{Schema}].[PhoenixRecord] WHERE UserId = @userId", cancellationToken, localUserId);

        var chartIds = await ReadChartIds(connection, transaction, cancellationToken);

        await Insert(connection, transaction, "PhoenixRecord",
            scores.Where(s => chartIds.Contains(s.ChartId)), (row, s) =>
            {
                row["Id"] = Guid.NewGuid();
                row["UserId"] = localUserId;
                row["ChartId"] = s.ChartId;
                row[MixIdColumn] = MixIds.For(s.Mix);
                row["SeasonId"] = (short)0;
                row["RecordedDate"] = s.RecordedAt;
                row["Score"] = (object?)s.Score ?? DBNull.Value;
                row["LetterGrade"] = (object?)s.LetterGrade ?? DBNull.Value;
                row["Plate"] = (object?)s.Plate ?? DBNull.Value;
                row["IsBroken"] = s.IsBroken;
                row["Source"] = (object?)s.Source ?? DBNull.Value;
                row["Perfects"] = (object?)s.Perfects ?? DBNull.Value;
                row["Greats"] = (object?)s.Greats ?? DBNull.Value;
                row["Goods"] = (object?)s.Goods ?? DBNull.Value;
                row["Bads"] = (object?)s.Bads ?? DBNull.Value;
                row["Misses"] = (object?)s.Misses ?? DBNull.Value;
                row["MaxCombo"] = (object?)s.MaxCombo ?? DBNull.Value;
            }, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task<HashSet<Guid>> ReadChartIds(SqlConnection connection, SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        var ids = new HashSet<Guid>();
        await using var command = new SqlCommand($"SELECT Id FROM [{Schema}].[Chart]", connection, transaction);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) ids.Add(reader.GetGuid(0));

        return ids;
    }

    private static async Task Execute(SqlConnection connection, SqlTransaction transaction, string sql,
        CancellationToken cancellationToken, Guid? userId = null)
    {
        await using var command = new SqlCommand(sql, connection, transaction);
        if (userId != null) command.Parameters.AddWithValue("@userId", userId.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task Insert<T>(SqlConnection connection, SqlTransaction transaction, string table,
        IEnumerable<T> rows, Action<DataRow, T> map, CancellationToken cancellationToken)
    {
        var schemaTable = new DataTable();
        await using (var schemaCommand =
                     new SqlCommand($"SELECT TOP 0 * FROM [{Schema}].[{table}]", connection, transaction))
        await using (var schemaReader = await schemaCommand.ExecuteReaderAsync(cancellationToken))
        {
            schemaTable.Load(schemaReader);
        }

        var count = 0;
        foreach (var item in rows)
        {
            var dataRow = schemaTable.NewRow();
            foreach (DataColumn column in schemaTable.Columns) dataRow[column] = DBNull.Value;
            try
            {
                map(dataRow, item);
                schemaTable.Rows.Add(dataRow);
            }
            catch (Exception e) when (e is ArgumentException or DataException)
            {
                throw new InvalidOperationException(
                    $"Could not stage a row for [{Schema}].[{table}]: {e.Message}", e);
            }

            count++;
        }

        if (count == 0) return;

        using var bulkCopy = new SqlBulkCopy(connection,
            SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.KeepNulls, transaction)
        {
            DestinationTableName = $"[{Schema}].[{table}]",
            BulkCopyTimeout = 300
        };
        foreach (DataColumn column in schemaTable.Columns)
            bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);

        await bulkCopy.WriteToServerAsync(schemaTable, cancellationToken);
    }
}
