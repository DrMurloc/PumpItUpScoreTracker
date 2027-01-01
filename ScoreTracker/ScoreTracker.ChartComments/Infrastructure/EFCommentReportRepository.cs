using Microsoft.EntityFrameworkCore;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Domain;
using ScoreTracker.ChartComments.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.ChartComments.Infrastructure;

internal sealed class EFCommentReportRepository : ICommentReportRepository
{
    private static readonly string[] EscalatingReasons = Enum.GetValues<CommentReportReason>()
        .Where(CommentReportRouting.EscalatesToSite)
        .Select(r => r.ToString())
        .ToArray();

    private static readonly string[] SiteOnlyReasons = Enum.GetValues<CommentReportReason>()
        .Where(CommentReportRouting.IsSiteOnly)
        .Select(r => r.ToString())
        .ToArray();

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFCommentReportRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task Save(CommentReport report, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entity = await database.Set<CommentReportEntity>()
            .FirstOrDefaultAsync(r => r.Id == report.Id, cancellationToken);

        if (entity == null)
        {
            entity = new CommentReportEntity
            {
                Id = report.Id,
                CommentId = report.CommentId,
                ReporterUserId = report.ReporterUserId,
                Reason = report.Reason.ToString(),
                RenderingLocale = report.RenderingLocale,
                CreatedAt = report.CreatedAt
            };
            await database.Set<CommentReportEntity>().AddAsync(entity, cancellationToken);
        }

        entity.CommunityResolvedAt = report.CommunityResolvedAt;
        entity.CommunityResolvedByUserId = report.CommunityResolvedByUserId;
        entity.SiteResolvedAt = report.SiteResolvedAt;
        entity.SiteResolvedByUserId = report.SiteResolvedByUserId;

        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<CommentReport?> GetById(Guid reportId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entity = await database.Set<CommentReportEntity>().AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == reportId, cancellationToken);

        return entity == null ? null : Hydrate(entity);
    }

    public async Task<bool> HasOpenFrom(Guid commentId, Guid reporterUserId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var publicKind = nameof(CommentAudienceKind.Public);
        var communityKind = nameof(CommentAudienceKind.Community);

        return await (
                from report in database.Set<CommentReportEntity>()
                join comment in database.Set<CommentEntity>() on report.CommentId equals comment.Id
                where report.CommentId == commentId && report.ReporterUserId == reporterUserId &&
                      ((comment.Audience == publicKind && report.SiteResolvedAt == null) ||
                       (comment.Audience == communityKind &&
                        (SiteOnlyReasons.Contains(report.Reason)
                            ? report.SiteResolvedAt == null
                            : report.CommunityResolvedAt == null ||
                              (EscalatingReasons.Contains(report.Reason) && report.SiteResolvedAt == null))))
                select report.Id)
            .AnyAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CommentReport>> GetOpenForComment(Guid commentId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entities = await database.Set<CommentReportEntity>()
            .Where(r => r.CommentId == commentId &&
                        (r.CommunityResolvedAt == null || r.SiteResolvedAt == null))
            .ToArrayAsync(cancellationToken);

        return entities.Select(Hydrate).ToArray();
    }

    public async Task<IReadOnlyList<ReportQueueRow>> GetOpenForCommunities(
        IReadOnlyCollection<Guid> communityIds, CancellationToken cancellationToken = default)
    {
        if (communityIds.Count == 0) return Array.Empty<ReportQueueRow>();

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var rows = await (
                from report in database.Set<CommentReportEntity>().AsNoTracking()
                join comment in database.Set<CommentEntity>().AsNoTracking()
                    on report.CommentId equals comment.Id
                where comment.DeletedAt == null &&
                      report.CommunityResolvedAt == null &&
                      !SiteOnlyReasons.Contains(report.Reason) &&
                      comment.CommunityId != null &&
                      communityIds.Contains(comment.CommunityId.Value)
                orderby report.CreatedAt
                select new { report, comment })
            .ToArrayAsync(cancellationToken);

        return rows.Select(x => Hydrate(x.report, x.comment)).ToArray();
    }

    public async Task<IReadOnlyList<ReportQueueRow>> GetOpenForSite(
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var rows = await OpenForSite(database).OrderBy(each => each.Report.CreatedAt).ToArrayAsync(cancellationToken);

        return rows.Select(x => Hydrate(x.Report, x.Comment)).ToArray();
    }

    public async Task<int> CountOpenForSite(CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await OpenForSite(database).CountAsync(cancellationToken);
    }

    private static IQueryable<OpenReport> OpenForSite(ChartAttemptDbContext database)
    {
        var publicKind = nameof(CommentAudienceKind.Public);
        var communityKind = nameof(CommentAudienceKind.Community);

        return from report in database.Set<CommentReportEntity>().AsNoTracking()
            join comment in database.Set<CommentEntity>().AsNoTracking()
                on report.CommentId equals comment.Id
            where comment.DeletedAt == null &&
                  report.SiteResolvedAt == null &&
                  (comment.Audience == publicKind ||
                   (comment.Audience == communityKind &&
                    (EscalatingReasons.Contains(report.Reason) ||
                     SiteOnlyReasons.Contains(report.Reason))))
            select new OpenReport { Report = report, Comment = comment };
    }

    private static ReportQueueRow Hydrate(CommentReportEntity report, CommentEntity comment)
    {
        return new ReportQueueRow(report.Id, comment.Id, comment.ChartId, comment.UserId,
            comment.CommunityId, comment.Text, report.ReporterUserId,
            ParseReason(report.Reason),
            report.CreatedAt, report.RenderingLocale);
    }

    private static CommentReport Hydrate(CommentReportEntity entity)
    {
        return CommentReport.FromStorage(new CommentReportState(entity.Id, entity.CommentId,
            entity.ReporterUserId, ParseReason(entity.Reason),
            entity.RenderingLocale, entity.CreatedAt, entity.CommunityResolvedAt,
            entity.CommunityResolvedByUserId, entity.SiteResolvedAt, entity.SiteResolvedByUserId));
    }

    private static CommentReportReason ParseReason(string stored)
    {
        return Enum.TryParse<CommentReportReason>(stored, out var reason) && Enum.IsDefined(reason)
            ? reason
            : CommentReportReason.OffTopic;
    }

    private sealed class OpenReport
    {
        public required CommentReportEntity Report { get; init; }

        public required CommentEntity Comment { get; init; }
    }
}
