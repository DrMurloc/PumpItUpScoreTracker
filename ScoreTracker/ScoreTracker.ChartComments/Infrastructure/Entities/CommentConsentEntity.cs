using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.ChartComments.Infrastructure.Entities;

[Index(nameof(UserId), IsUnique = true)]
internal sealed class CommentConsentEntity
{
    [Key] public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public DateTimeOffset AgreedToTermsAt { get; set; }

    public int TermsVersion { get; set; }

    public DateTimeOffset? ConsentedToPublicIdentityAt { get; set; }
}
