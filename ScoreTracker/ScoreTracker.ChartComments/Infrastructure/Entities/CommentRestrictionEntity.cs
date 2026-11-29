using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.ChartComments.Infrastructure.Entities;

[Index(nameof(CommunityId))]
[PurgeKey(nameof(UserId))]
internal sealed class CommentRestrictionEntity
{
    [Key] public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public Guid CommunityId { get; set; }

    public Guid RestrictedByUserId { get; set; }

    [MaxLength(500)] public string? Reason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? LiftedAt { get; set; }
}
