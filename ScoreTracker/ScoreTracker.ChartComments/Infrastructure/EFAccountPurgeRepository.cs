using Microsoft.EntityFrameworkCore;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Domain;
using ScoreTracker.ChartComments.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.ChartComments.Infrastructure;

internal sealed class EFAccountPurgeRepository : IAccountPurgeRepository
{
    internal static readonly Type[] UserOwned =
    {
        typeof(CommentArchiveEntity),
        typeof(CommentReportEntity),
        typeof(CommentRestrictionEntity)
    };

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;
    private readonly IDateTimeOffsetAccessor _clock;

    public EFAccountPurgeRepository(IDbContextFactory<ChartAttemptDbContext> factory,
        IDateTimeOffsetAccessor clock)
    {
        _factory = factory;
        _clock = clock;
    }

    public async Task<IReadOnlyList<Guid>> DeleteAllForUser(Guid userId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty) return Array.Empty<Guid>();

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var now = _clock.Now;

        var comments = database.Set<CommentEntity>();
        var mine = comments.Where(c => c.UserId == userId);

        var heldOpen = await mine
            .Where(c => c.ParentCommentId == null && comments.Any(r => r.ParentCommentId == c.Id))
            .ToArrayAsync(cancellationToken);

        foreach (var root in heldOpen)
        {
            var comment = Comment.FromStorage(new CommentState(root.Id, root.ChartId, root.UserId,
                CommentAudience.Public, root.ParentCommentId, root.Text, root.CreatedAt, root.EditedAt,
                root.DeletedAt, root.DeletedByUserId, root.SourceLanguage));
            comment.TombstoneForPurge(now);

            root.UserId = comment.UserId;
            root.Text = comment.Text;
            root.SourceLanguage = null;
            root.DeletedAt = comment.DeletedAt;
            root.DeletedByUserId = comment.DeletedByUserId;
        }

        await database.SaveChangesAsync(cancellationToken);

        var myCommentIds = await comments
            .Where(c => c.UserId == userId)
            .Select(c => c.Id)
            .ToArrayAsync(cancellationToken);
        var tombstonedIds = heldOpen.Select(r => r.Id).ToArray();

        await database.Set<CommentRevisionEntity>()
            .Where(r => myCommentIds.Contains(r.CommentId) || tombstonedIds.Contains(r.CommentId))
            .ExecuteDeleteAsync(cancellationToken);

        await database.Set<CommentRenderingEntity>()
            .Where(r => myCommentIds.Contains(r.CommentId) || tombstonedIds.Contains(r.CommentId))
            .ExecuteDeleteAsync(cancellationToken);

        await database.Set<CommentVoteEntity>()
            .Where(v => v.UserId == userId || myCommentIds.Contains(v.CommentId))
            .ExecuteDeleteAsync(cancellationToken);

        await database.Set<CommentReportEntity>()
            .Where(r => myCommentIds.Contains(r.CommentId) || tombstonedIds.Contains(r.CommentId))
            .ExecuteDeleteAsync(cancellationToken);

        await comments.Where(c => c.UserId == userId).ExecuteDeleteAsync(cancellationToken);

        await database.Set<CommentConsentEntity>()
            .Where(c => c.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        await UserDataPurge.DeleteAll(_factory, UserOwned, userId, cancellationToken);

        return myCommentIds.Concat(tombstonedIds).Distinct().ToArray();
    }
}
