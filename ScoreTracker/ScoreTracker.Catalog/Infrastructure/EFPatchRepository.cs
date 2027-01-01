using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class EFPatchRepository(IDbContextFactory<ChartAttemptDbContext> factory) : IPatchRepository
{
    private const int TheUpdateItself = 0;

    public async Task<IReadOnlyList<KeptPatch>> GetAll(CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var rows = await database.Set<PatchSongEntity>().AsNoTracking().OrderBy(row => row.Place).ToArrayAsync(cancellationToken);
        return rows.GroupBy(row => row.Version).OrderByDescending(patch => PatchNumber.Of(patch.Key)).Select(patch => new KeptPatch(patch.Key, patch.First().Day,
            patch.Where(row => row.Place == TheUpdateItself).SelectMany(row => PatchJson.Read<PatchDisagreement[]>(row.Plan)).ToArray(),
            patch.Where(row => row.Place != TheUpdateItself).Select(row => new KeptSong(row.Place, PatchJson.Read<PatchSongRecord>(row.Plan), row.State == nameof(KeptState.IsIn))).ToArray())).ToArray();
    }

    public async Task<(int NamesWithoutAChart, IReadOnlyList<(string Version, KeptSong Song)> Left)> GetUpkeep(string aliases, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var isIn = nameof(KeptState.IsIn);
        var rows = await database.Set<ExternalChartAliasEntity>().Where(alias => alias.Source == aliases && alias.ChartId == null).GroupBy(alias => alias.Source).Select(names => new { Version = "", Place = 0, Plan = "", Names = names.Count() })
            .Concat(database.Set<PatchSongEntity>().Where(song => song.State != isIn).Select(song => new { song.Version, song.Place, song.Plan, Names = 0 })).ToArrayAsync(cancellationToken);
        return (rows.Sum(row => row.Names), rows.Where(row => row.Plan.Length > 0).Select(row => (row.Version, new KeptSong(row.Place, PatchJson.Read<PatchSongRecord>(row.Plan), false))).ToArray());
    }

    public async Task Keep(KeptPatch patch, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var rows = await database.Set<PatchSongEntity>().ToArrayAsync(cancellationToken);
        var own = rows.Where(row => row.Version == patch.Version).ToDictionary(row => row.Place);
        database.RemoveRange(rows.Where(row => row.Version != patch.Version ? row.State == nameof(KeptState.IsIn) : row.Place != TheUpdateItself && patch.Songs.All(song => song.Place != row.Place)));
        if (!own.TryGetValue(TheUpdateItself, out var itself)) database.Add(itself = new PatchSongEntity { Version = patch.Version, Place = TheUpdateItself, State = nameof(KeptState.IsIn) });
        (itself.Day, itself.Plan) = (patch.Day, PatchJson.Write(patch.Loose.ToArray()));
        foreach (var song in patch.Songs)
        {
            if (!own.TryGetValue(song.Place, out var row)) database.Add(row = new PatchSongEntity { Version = patch.Version, Place = song.Place });
            row.Day = patch.Day;
            Write(row, song);
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task Keep(string version, KeptSong song, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        Write(await database.Set<PatchSongEntity>().SingleAsync(row => row.Version == version && row.Place == song.Place, cancellationToken), song);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> MayAsk(string version, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<PatchSongEntity>().Where(row => row.Version == version && row.Place == TheUpdateItself && row.AskedAt == null).ExecuteUpdateAsync(row => row.SetProperty(each => each.AskedAt, now), cancellationToken) == 1;
    }

    private static void Write(PatchSongEntity row, KeptSong song)
    {
        (row.State, row.Plan) = (song.State.ToString(), PatchJson.Write(song.Song));
    }
}
