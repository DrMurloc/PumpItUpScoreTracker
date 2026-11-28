using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.Identity.Infrastructure.Entities;

[Index(nameof(UserId))]
internal sealed class AccountDeletionRequestEntity
{
    [Key] public Guid Id { get; set; }

    [Required] public Guid UserId { get; set; }

    [Required] public DateTimeOffset RequestedAt { get; set; }

    [Required]
    public DateTimeOffset PurgeAfter { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }

    public DateTimeOffset? PurgedAt { get; set; }

    [Required] public bool WasPublic { get; set; }

    [MaxLength(100)] public string? GameTag { get; set; }
}
