using System.Diagnostics;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace ScoreTracker.Data.Persistence;

public static class IdSlices
{
    public const int Count = 128;

    public static IQueryable<TRow> Slice<TRow>(this IQueryable<TRow> rows, Expression<Func<TRow, Guid>> id, int slice,
        int count = Count)
    {
        var from = StartOf(slice, count);
        rows = rows.Where(On(id, i => i >= from));
        if (slice == count - 1) return rows;

        var until = StartOf(slice + 1, count);
        return rows.Where(On(id, i => i < until));
    }

    public static async IAsyncEnumerable<T> ReadInSlices<TRow, T>(
        this IDbContextFactory<ChartAttemptDbContext> factory, Expression<Func<TRow, Guid>> id,
        Func<IQueryable<TRow>, IQueryable<T>> read, int count = Count,
        [EnumeratorCancellation] CancellationToken cancellationToken = default) where TRow : class
    {
        for (var slice = 0; slice < count; slice++)
        {
            var started = Stopwatch.GetTimestamp();
            await using (var database = await factory.CreateDbContextAsync(cancellationToken))
            {
                await foreach (var row in read(database.Set<TRow>().AsNoTracking().Slice(id, slice, count))
                                   .AsAsyncEnumerable().WithCancellation(cancellationToken))
                    yield return row;
            }

            await SmallPieces.RestSince(started, cancellationToken);
        }
    }

    private static Expression<Func<TRow, bool>> On<TRow>(Expression<Func<TRow, Guid>> id,
        Expression<Func<Guid, bool>> test)
    {
        return Expression.Lambda<Func<TRow, bool>>(
            ReplacingExpressionVisitor.Replace(test.Parameters[0], id.Body, test.Body), id.Parameters);
    }

    private static Guid StartOf(int slice, int count) =>
        new($"00000000-0000-0000-0000-{slice * 256 / count:x2}0000000000");
}
