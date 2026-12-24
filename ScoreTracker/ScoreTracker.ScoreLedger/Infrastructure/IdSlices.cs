using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal static class IdSlices
{
    public const int Count = 128;

    public static IQueryable<TRow> Slice<TRow>(this IQueryable<TRow> rows, Expression<Func<TRow, Guid>> id, int slice)
    {
        var from = StartOf(slice);
        rows = rows.Where(On(id, i => i >= from));
        if (slice == Count - 1) return rows;

        var until = StartOf(slice + 1);
        return rows.Where(On(id, i => i < until));
    }

    private static Expression<Func<TRow, bool>> On<TRow>(Expression<Func<TRow, Guid>> id,
        Expression<Func<Guid, bool>> test)
    {
        return Expression.Lambda<Func<TRow, bool>>(
            ReplacingExpressionVisitor.Replace(test.Parameters[0], id.Body, test.Body), id.Parameters);
    }

    private static Guid StartOf(int slice) => new($"00000000-0000-0000-0000-{slice * 256 / Count:x2}0000000000");
}
