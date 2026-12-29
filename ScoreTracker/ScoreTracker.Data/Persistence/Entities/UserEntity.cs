using System.ComponentModel.DataAnnotations;
using ScoreTracker.Domain.Models;

namespace ScoreTracker.Data.Persistence.Entities;

public sealed class UserEntity
{
    [Key] public Guid Id { get; set; }

    [Required] [MaxLength(100)] public string Name { get; set; } = string.Empty;
    [Required] public bool IsPublic { get; set; }
    public string? GameTag { get; set; }
    [Required] public string ProfileImage { get; set; }
    public string? CountryName { get; set; }

    [MaxLength(2)]
    public string? State { get; set; }

    [MaxLength(400)]
    public string? ImportedProfileImage { get; set; }

    [Required]
    public bool AvatarIsPinned { get; set; }
    [Required] public bool IsContentLocked { get; set; }
    [Required] public DateTimeOffset ClaimsInvalidatedAt { get; set; }

    [Required]
    public int DeepScansRemaining { get; set; } = DeepScanAllowance.PerMonth;

    [Required] public bool SignsInWithToken { get; set; }
}