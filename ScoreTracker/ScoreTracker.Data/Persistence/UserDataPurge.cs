using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.Data.Persistence;

public static class UserDataPurge
{
    private const int RowsAtOnce = 200;

    private static readonly MethodInfo DeleteForMethod =
        typeof(UserDataPurge).GetMethod(nameof(DeleteFor), BindingFlags.Public | BindingFlags.Static)!;

    private static readonly MethodInfo DeleteForNullableMethod =
        typeof(UserDataPurge).GetMethod(nameof(DeleteForNullable), BindingFlags.Public | BindingFlags.Static)!;

    private static readonly ConcurrentDictionary<Type, (MethodInfo Bound, string Column)> Plans = new();

    public static async Task DeleteAll(IDbContextFactory<ChartAttemptDbContext> factory,
        IReadOnlyList<Type> userOwned, Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        foreach (var entityType in userOwned)
        {
            var (bound, column) = Plans.GetOrAdd(entityType, t => PlanFor(database, t));
            int deleted;
            do
            {
                var started = Stopwatch.GetTimestamp();
                deleted = await (Task<int>)bound.Invoke(null,
                    new object[] { database, column, userId, cancellationToken })!;
                await Task.Delay(Stopwatch.GetElapsedTime(started), cancellationToken);
            } while (deleted == RowsAtOnce);
        }
    }

    public static Task<int> DeleteFor<TEntity>(ChartAttemptDbContext database, string column, Guid userId,
        CancellationToken cancellationToken) where TEntity : class
    {
        return database.Set<TEntity>().IgnoreQueryFilters().Where(e => EF.Property<Guid>(e, column) == userId)
            .Take(RowsAtOnce).ExecuteDeleteAsync(cancellationToken);
    }

    public static Task<int> DeleteForNullable<TEntity>(ChartAttemptDbContext database, string column, Guid userId,
        CancellationToken cancellationToken) where TEntity : class
    {
        return database.Set<TEntity>().IgnoreQueryFilters().Where(e => EF.Property<Guid?>(e, column) == userId)
            .Take(RowsAtOnce).ExecuteDeleteAsync(cancellationToken);
    }

    private static (MethodInfo Bound, string Column) PlanFor(ChartAttemptDbContext database, Type entityType)
    {
        var mapped = database.Model.FindEntityType(entityType)
                     ?? throw new InvalidOperationException(
                         $"{entityType.Name} is not mapped on the shared context — a vertical declared it " +
                         "user-owned but never contributed it to the model.");

        var guids = mapped.GetProperties()
            .Where(p => p.ClrType == typeof(Guid) || p.ClrType == typeof(Guid?))
            .ToArray();
        var declared = entityType.GetCustomAttribute<PurgeKeyAttribute>()?.PropertyName;
        var candidates = guids.Where(p => p.Name.EndsWith("UserId", StringComparison.Ordinal)).ToArray();

        var key = declared is not null
            ? guids.FirstOrDefault(p => p.Name == declared)
              ?? throw new InvalidOperationException(
                  $"{entityType.Name} declares [PurgeKey(\"{declared}\")] but has no mapped Guid property " +
                  "by that name, so the purge has nothing to key on. The name is the property's, not the " +
                  "column's.")
            : candidates.Length switch
            {
                1 => candidates[0],
                0 => throw new InvalidOperationException(
                    $"{entityType.Name} has no Guid *UserId property, so there is nothing to key a purge on."),
                _ => throw new InvalidOperationException(
                    $"{entityType.Name} carries several user keys " +
                    $"({string.Join(", ", candidates.Select(c => c.Name))}) and does not say which one owns " +
                    "the row. Mark it [PurgeKey(nameof(...))] with the key whose user the row belongs to — " +
                    "the others point at different people, and deleting on one of those takes their data.")
            };

        var method = key.ClrType == typeof(Guid?) ? DeleteForNullableMethod : DeleteForMethod;
        return (method.MakeGenericMethod(entityType), key.Name);
    }
}
