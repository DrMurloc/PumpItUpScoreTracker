using Microsoft.EntityFrameworkCore;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Domain;
using ScoreTracker.ChartComments.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.ChartComments.Infrastructure;

internal sealed class EFCommentRepository : ICommentRepository
{
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFCommentRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<CommentRow>> GetForChart(Guid chartId, CommentAudience audience,
        Guid viewerId, CommentSort sort, int takeRoots, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);

        var visible = Visible(database, chartId, audience, viewerId);

        var rootIds = await Order(visible.Where(c => c.ParentCommentId == null), database, sort)
            .Take(takeRoots)
            .Select(c => c.Id)
            .ToArrayAsync(cancellationToken);

        var rows = await visible
            .Where(c => (c.ParentCommentId == null && rootIds.Contains(c.Id))
                        || (c.ParentCommentId != null && rootIds.Contains(c.ParentCommentId.Value)))
            .Select(c => new
            {
                Comment = c,
                Votes = database.Set<CommentVoteEntity>().Count(v => v.CommentId == c.Id),
                ViewerVoted = viewerId != Guid.Empty
                              && database.Set<CommentVoteEntity>()
                                  .Any(v => v.CommentId == c.Id && v.UserId == viewerId)
            })
            .ToArrayAsync(cancellationToken);

        var rank = rootIds.Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);

        return rows
            .OrderBy(r => rank[r.Comment.ParentCommentId ?? r.Comment.Id])
            .ThenBy(r => r.Comment.ParentCommentId == null ? 0 : 1)
            .ThenBy(r => r.Comment.CreatedAt)
            .Select(r => ToRow(r.Comment, r.Votes, r.ViewerVoted))
            .ToArray();
    }

    public async Task<IReadOnlyList<CommentRow>> GetAnchoredForChart(Guid chartId, CommentAudience audience,
        Guid viewerId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);

        var scoped = Visible(database, chartId, audience, viewerId)
            .Where(c => c.ParentCommentId == null && c.AnchorAt != null && c.DeletedAt == null);
        var privateKind = nameof(CommentAudienceKind.Private);
        var roots = audience.IsPrivate
            ? scoped
            : scoped.Union(database.Set<CommentEntity>().AsNoTracking()
                .Where(c => c.ChartId == chartId && c.Audience == privateKind
                            && c.UserId == viewerId && viewerId != Guid.Empty
                            && c.ParentCommentId == null && c.AnchorAt != null && c.DeletedAt == null));
        var rootIds = await roots.Select(c => c.Id).ToArrayAsync(cancellationToken);

        var rows = await database.Set<CommentEntity>().AsNoTracking()
            .Where(c => rootIds.Contains(c.Id)
                        || (c.ParentCommentId != null && rootIds.Contains(c.ParentCommentId.Value)))
            .Select(c => new
            {
                Comment = c,
                Votes = database.Set<CommentVoteEntity>().Count(v => v.CommentId == c.Id),
                ViewerVoted = viewerId != Guid.Empty
                              && database.Set<CommentVoteEntity>()
                                  .Any(v => v.CommentId == c.Id && v.UserId == viewerId)
            })
            .ToArrayAsync(cancellationToken);

        var rootOrder = rows.Where(r => r.Comment.ParentCommentId == null)
            .ToDictionary(r => r.Comment.Id, r => (Second: r.Comment.AnchorAt ?? 0m, r.Comment.CreatedAt));

        return rows
            .Select(r => (Row: r, Root: rootOrder.GetValueOrDefault(r.Comment.ParentCommentId ?? r.Comment.Id,
                (Second: r.Comment.AnchorAt ?? 0m, CreatedAt: r.Comment.CreatedAt))))
            .OrderBy(x => x.Root.Second)
            .ThenBy(x => x.Root.CreatedAt)
            .ThenBy(x => x.Row.Comment.ParentCommentId == null ? 0 : 1)
            .ThenBy(x => x.Row.Comment.CreatedAt)
            .Select(x => ToRow(x.Row.Comment, x.Row.Votes, x.Row.ViewerVoted))
            .ToArray();
    }

    public async Task<IReadOnlyDictionary<CommentAudience, int>> CountAnchoredForChart(Guid chartId, Guid viewerId,
        IReadOnlyList<CommentAudience> audiences, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);

        var wantPublic = audiences.Any(a => a.IsPublic);
        var wantNotes = audiences.Any(a => a.IsPrivate) && viewerId != Guid.Empty;
        var clubs = audiences
            .Where(a => a.Kind == CommentAudienceKind.Community && a.CommunityId != null)
            .Select(a => a.CommunityId!.Value)
            .ToArray();
        var publicKind = nameof(CommentAudienceKind.Public);
        var privateKind = nameof(CommentAudienceKind.Private);
        var communityKind = nameof(CommentAudienceKind.Community);

        var rows = await database.Set<CommentEntity>().AsNoTracking()
            .Where(c => c.ChartId == chartId && c.ParentCommentId == null && c.AnchorAt != null && c.DeletedAt == null)
            .Where(c => (wantPublic && c.Audience == publicKind)
                        || (wantNotes && c.Audience == privateKind && c.UserId == viewerId)
                        || (c.Audience == communityKind && c.CommunityId != null && clubs.Contains(c.CommunityId.Value)))
            .GroupBy(c => new { c.Audience, c.CommunityId })
            .Select(g => new { g.Key.Audience, g.Key.CommunityId, Count = g.Count() })
            .ToArrayAsync(cancellationToken);

        var counts = audiences.Distinct().ToDictionary(a => a, _ => 0);
        foreach (var row in rows)
        {
            var audience = row.Audience switch
            {
                nameof(CommentAudienceKind.Private) => CommentAudience.Private,
                nameof(CommentAudienceKind.Community) => CommentAudience.Community(row.CommunityId!.Value),
                _ => CommentAudience.Public
            };
            if (counts.ContainsKey(audience)) counts[audience] = row.Count;
        }

        return counts;
    }

    public async Task<int> CountRoots(Guid chartId, CommentAudience audience, Guid viewerId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);

        return await Visible(database, chartId, audience, viewerId)
            .CountAsync(c => c.ParentCommentId == null, cancellationToken);
    }

    public async Task<Comment?> GetById(Guid commentId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entity = await database.Set<CommentEntity>()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == commentId, cancellationToken);

        return entity == null ? null : Hydrate(entity);
    }

    public async Task<bool> HasReplies(Guid commentId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);

        return await database.Set<CommentEntity>()
            .AnyAsync(c => c.ParentCommentId == commentId, cancellationToken);
    }

    public async Task Save(Comment comment, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entity = await database.Set<CommentEntity>()
            .FirstOrDefaultAsync(c => c.Id == comment.Id, cancellationToken);

        if (entity == null)
        {
            entity = new CommentEntity
            {
                Id = comment.Id,
                ChartId = comment.ChartId,
                Audience = comment.Audience.Kind.ToString(),
                CommunityId = comment.Audience.CommunityId,
                ParentCommentId = comment.ParentCommentId,
                CreatedAt = comment.CreatedAt,
                AnchorAt = comment.AnchorAt
            };
            await database.Set<CommentEntity>().AddAsync(entity, cancellationToken);
        }

        entity.UserId = comment.UserId;
        entity.Text = comment.Text;
        entity.SourceLanguage = comment.SourceLanguage;
        entity.TranslationQueuedAt = comment.TranslationQueuedAt;
        entity.EditedAt = comment.EditedAt;
        entity.DeletedAt = comment.DeletedAt;
        entity.DeletedByUserId = comment.DeletedByUserId;

        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task WriteRevision(Guid commentId, string replacedText, DateTimeOffset replacedAt,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<CommentRevisionEntity>().AddAsync(new CommentRevisionEntity
        {
            Id = Guid.NewGuid(),
            CommentId = commentId,
            Text = replacedText,
            ReplacedAt = replacedAt
        }, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task AddVote(Guid commentId, Guid userId, DateTimeOffset at,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        if (await database.Set<CommentVoteEntity>()
                .AnyAsync(v => v.CommentId == commentId && v.UserId == userId, cancellationToken))
            return;

        await database.Set<CommentVoteEntity>().AddAsync(new CommentVoteEntity
        {
            Id = Guid.NewGuid(),
            CommentId = commentId,
            UserId = userId,
            CreatedAt = at
        }, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveVote(Guid commentId, Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<CommentVoteEntity>()
            .Where(v => v.CommentId == commentId && v.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private static IQueryable<CommentEntity> Visible(ChartAttemptDbContext database, Guid chartId,
        CommentAudience audience, Guid viewerId)
    {
        var kind = audience.Kind.ToString();
        var query = database.Set<CommentEntity>().AsNoTracking()
            .Where(c => c.ChartId == chartId && c.Audience == kind);

        if (audience.Kind == CommentAudienceKind.Community)
            query = query.Where(c => c.CommunityId == audience.CommunityId);

        if (audience.IsPrivate)
            query = query.Where(c => c.UserId == viewerId && viewerId != Guid.Empty);

        return query;
    }

    private static IQueryable<CommentEntity> Order(IQueryable<CommentEntity> roots,
        ChartAttemptDbContext database, CommentSort sort)
    {
        return sort == CommentSort.Newest
            ? roots.OrderByDescending(c => c.CreatedAt)
            : roots.OrderByDescending(c => database.Set<CommentVoteEntity>().Count(v => v.CommentId == c.Id))
                .ThenByDescending(c => c.CreatedAt);
    }

    private static CommentRow ToRow(CommentEntity entity, int votes, bool viewerVoted)
    {
        return new CommentRow(entity.Id, entity.ChartId, entity.UserId, entity.ParentCommentId, entity.Text,
            entity.CreatedAt, entity.EditedAt, entity.DeletedAt, entity.DeletedByUserId, votes, viewerVoted,
            entity.SourceLanguage, entity.TranslationQueuedAt, entity.AnchorAt,
            entity.Audience == nameof(CommentAudienceKind.Private));
    }

    private static Comment Hydrate(CommentEntity entity)
    {
        var audience = entity.Audience switch
        {
            nameof(CommentAudienceKind.Private) => CommentAudience.Private,
            nameof(CommentAudienceKind.Community) => CommentAudience.Community(entity.CommunityId!.Value),
            _ => CommentAudience.Public
        };

        return Comment.FromStorage(new CommentState(entity.Id, entity.ChartId, entity.UserId, audience,
            entity.ParentCommentId, entity.Text, entity.CreatedAt, entity.EditedAt, entity.DeletedAt,
            entity.DeletedByUserId, entity.SourceLanguage, entity.TranslationQueuedAt, entity.AnchorAt));
    }
}
