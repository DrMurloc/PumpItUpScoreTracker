using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.Communities.Infrastructure.Entities
{
    [Index(nameof(CommunityId), nameof(UserId), IsUnique = true)]
    [Index(nameof(CommunityId), nameof(Role))]
    [PurgeKey(nameof(UserId))]
    internal sealed class CommunityMembershipEntity
    {
        [Key] public Guid Id { get; set; }
        public Guid CommunityId { get; set; }
        public Guid UserId { get; set; }

        [MaxLength(20)] public string Role { get; set; } = "Member";
        public int Permissions { get; set; }
        public Guid? GrantedByUserId { get; set; }
        public DateTimeOffset? JoinedAt { get; set; }
    }
}
