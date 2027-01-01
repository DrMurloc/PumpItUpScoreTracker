using Microsoft.EntityFrameworkCore;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.CommunityTools.Infrastructure;

internal sealed class EFToolActivityRepository : IToolActivityRepository
{
    private const string TimedOut = nameof(WebhookFailureReason.Timeout);

    private static readonly string[] LostSessions =
        [nameof(ToolActivityKind.DeliveryRejected), nameof(ToolActivityKind.DeliveryTimedOut), nameof(ToolActivityKind.DeliveryUnreachable)];

    private static readonly string[] Sessions = [nameof(ToolActivityKind.DeliverySucceeded), .. LostSessions];

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFToolActivityRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task Record(Guid toolId, ToolActivityKind kind, DateTimeOffset at, string? detail = null,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<ToolActivityEntity>().AddAsync(new ToolActivityEntity
        {
            Id = Guid.NewGuid(), ToolId = toolId, EventType = kind.ToString(), OccurredAt = at,
            Count = 1, Detail = Truncate(detail)
        }, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task Increment(Guid toolId, ToolActivityKind kind, DateTimeOffset at,
        string? detail = null, CancellationToken cancellationToken = default)
    {
        var window = new DateTimeOffset(at.Year, at.Month, at.Day, at.Hour, 0, 0, at.Offset);
        var type = kind.ToString();
        var detailKey = Truncate(detail);

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var updated = await database.Set<ToolActivityEntity>()
            .Where(a => a.ToolId == toolId && a.EventType == type && a.WindowStart == window
                        && a.Detail == detailKey)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.Count, a => a.Count + 1)
                .SetProperty(a => a.OccurredAt, at), cancellationToken);

        if (updated > 0) return;

        await database.Set<ToolActivityEntity>().AddAsync(new ToolActivityEntity
        {
            Id = Guid.NewGuid(), ToolId = toolId, EventType = type, OccurredAt = at,
            WindowStart = window, Count = 1, Detail = detailKey
        }, cancellationToken);

        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await database.Set<ToolActivityEntity>()
                .Where(a => a.ToolId == toolId && a.EventType == type && a.WindowStart == window
                            && a.Detail == detailKey)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Count, a => a.Count + 1), cancellationToken);
        }
    }

    public async Task<IReadOnlyList<ToolActivityRecord>> GetRecent(Guid toolId, int limit,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);

        var activity = await database.Set<ToolActivityEntity>()
            .Where(a => a.ToolId == toolId)
            .OrderByDescending(a => a.OccurredAt)
            .Take(limit)
            .ToArrayAsync(cancellationToken);

        var deliveries = await database.Set<WebhookDeliveryEntity>()
            .Where(d => d.ToolId == toolId)
            .OrderByDescending(d => d.QueuedAt)
            .Take(limit)
            .ToArrayAsync(cancellationToken);

        return activity.Select(Map)
            .Concat(deliveries.Select(Map))
            .OrderByDescending(r => r.OccurredAt)
            .Take(limit)
            .ToArray();
    }

    public async Task<int> SumAllTime(Guid toolId, ToolActivityKind kind,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ToolActivityEntity>()
            .Where(a => a.ToolId == toolId && a.EventType == kind.ToString())
            .SumAsync(a => a.Count, cancellationToken);
    }

    public async Task<IReadOnlyList<ToolHealthRecord>> GetDaysOfAllTools(DateOnly since, DateTimeOffset firstTriesLostBefore, CancellationToken cancellationToken = default)
    {
        var from = new DateTimeOffset(since, TimeOnly.MinValue, TimeSpan.Zero);
        var longest = (int?)WebhookDeliveryClient.Timeout.TotalMilliseconds;
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var days = database.Set<WebhookDeliveryEntity>().Where(d => d.QueuedAt >= from && !d.IsTest)
            .Select(d => new { d.ToolId, At = d.QueuedAt, IsLost = d.Status == nameof(DeliveryStatus.Abandoned) || (d.Status == nameof(DeliveryStatus.Pending) && d.NextAttemptAt == null && d.QueuedAt < firstTriesLostBefore), d.FailureReason, d.LatencyMs })
            .Select(d => new { d.ToolId, d.At, Sent = 1, Lost = d.IsLost ? 1 : 0, TimedOut = d.IsLost && d.FailureReason == TimedOut ? 1 : 0, Calls = 0, d.LatencyMs })
            .Concat(database.Set<ToolActivityEntity>().Where(a => a.OccurredAt >= from && (a.EventType == nameof(ToolActivityKind.KeyUsed) || Sessions.Contains(a.EventType)))
                .Select(a => new { a.ToolId, At = a.OccurredAt, a.Count, IsCall = a.EventType == nameof(ToolActivityKind.KeyUsed), IsLost = LostSessions.Contains(a.EventType), HasTimedOut = a.EventType == nameof(ToolActivityKind.DeliveryTimedOut) || (a.EventType == nameof(ToolActivityKind.DeliveryRejected) && a.Detail == TimedOut) })
                .Select(a => new { a.ToolId, a.At, Sent = a.IsCall ? 0 : a.Count, Lost = a.IsLost ? a.Count : 0, TimedOut = a.HasTimedOut ? a.Count : 0, Calls = a.IsCall ? a.Count : 0, LatencyMs = a.HasTimedOut ? longest : null }))
            .GroupBy(each => new { each.ToolId, Day = EF.Functions.DateDiffDay(from, each.At) })
            .Select(day => new { day.Key.ToolId, day.Key.Day, Sent = day.Sum(each => each.Sent), Lost = day.Sum(each => each.Lost), TimedOut = day.Sum(each => each.TimedOut), Calls = day.Sum(each => each.Calls), LatencyMs = day.Max(each => each.LatencyMs) });
        var rows = await database.Set<ToolEntity>().LeftJoin(days, tool => tool.Id, day => day.ToolId, (tool, day) => new
            {
                tool.Id, tool.Name, tool.Visibility, tool.WebhookMode, Day = (int?)day!.Day, Sent = (int?)day.Sent, Lost = (int?)day.Lost, TimedOut = (int?)day.TimedOut, Calls = (int?)day.Calls, day.LatencyMs
            })
            .OrderBy(row => row.Name).ToArrayAsync(cancellationToken);
        return rows.GroupBy(row => (row.Id, row.Name, row.Visibility, row.WebhookMode)).Select(tool => new ToolHealthRecord(tool.Key.Id, tool.Key.Name,
            Enum.Parse<ToolVisibility>(tool.Key.Visibility), Enum.Parse<WebhookMode>(tool.Key.WebhookMode), 0,
            tool.Where(row => row.Day != null).Select(row => new ToolDayRecord(since.AddDays(row.Day!.Value), row.Sent ?? 0, row.Lost ?? 0, row.TimedOut ?? 0, row.Calls ?? 0,
                row.LatencyMs is { } ms ? TimeSpan.FromMilliseconds(ms) : null)).ToArray())).ToArray();
    }

    public async Task Prune(DateTimeOffset before, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<ToolActivityEntity>().Where(a => a.OccurredAt < before)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private static string? Truncate(string? detail)
    {
        return detail is null ? null : detail[..Math.Min(detail.Length, 200)];
    }

    private static ToolActivityRecord Map(ToolActivityEntity e)
    {
        return new ToolActivityRecord(e.Id, Enum.Parse<ToolActivityKind>(e.EventType), e.OccurredAt,
            e.WindowStart, e.Count, e.Detail, null, null, null, false);
    }

    private static ToolActivityRecord Map(WebhookDeliveryEntity d)
    {
        var status = Enum.Parse<DeliveryStatus>(d.Status);
        var reason = Enum.Parse<WebhookFailureReason>(d.FailureReason ?? nameof(WebhookFailureReason.None));

        var kind = status == DeliveryStatus.Succeeded
            ? ToolActivityKind.DeliverySucceeded
            : reason switch
            {
                WebhookFailureReason.Timeout => ToolActivityKind.DeliveryTimedOut,
                WebhookFailureReason.DnsFailure or WebhookFailureReason.TlsFailure =>
                    ToolActivityKind.DeliveryUnreachable,
                _ => ToolActivityKind.DeliveryRejected
            };

        return new ToolActivityRecord(d.Id, kind, d.QueuedAt, null, 1, d.RemoteBodySnippet,
            d.RemoteStatusCode, d.DeliveryId, d.Id,
            d.Body is not null && status != DeliveryStatus.Succeeded)
        {
            IsWaiting = status == DeliveryStatus.Pending
        };
    }
}
