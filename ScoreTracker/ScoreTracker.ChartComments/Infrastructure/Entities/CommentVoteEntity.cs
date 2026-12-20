using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.ChartComments.Infrastructure.Entities;

[Index(nameof(CommentId), nameof(UserId), IsUnique = true)]
[Index(nameof(UserId))]
internal sealed class CommentVoteEntity
{
    [Key] public Guid Id { get; set; }

    public Guid CommentId { get; set; }

    public Guid UserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
