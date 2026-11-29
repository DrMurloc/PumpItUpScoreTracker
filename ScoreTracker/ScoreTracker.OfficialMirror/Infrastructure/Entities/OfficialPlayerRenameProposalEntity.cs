using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.OfficialMirror.Infrastructure.Entities;

internal sealed class OfficialPlayerRenameProposalEntity
{
    [Key] public int Id { get; set; }
    public Guid MixId { get; set; }
    public int OldPlayerId { get; set; }

    public int? NewPlayerId { get; set; }

    [MaxLength(100)] public string OldUsername { get; set; } = string.Empty;
    [MaxLength(100)] public string? NewUsername { get; set; }

    [MaxLength(20)] public string Verdict { get; set; } = string.Empty;

    public int OldPlacements { get; set; }
    public int BoardsPresent { get; set; }

    public int ExactNonPgMatches { get; set; }

    public int ExactPerfectGames { get; set; }

    public int RunnerUpExactMatches { get; set; }

    public int SuspiciousAbsences { get; set; }

    public bool AvatarMatched { get; set; }

    [MaxLength(20)] public string Status { get; set; } = "Pending";

    public int CreatedSnapshotId { get; set; }
}
