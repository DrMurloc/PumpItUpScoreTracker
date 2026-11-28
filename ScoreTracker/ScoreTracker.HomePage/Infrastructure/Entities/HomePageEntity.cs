using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.HomePage.Infrastructure.Entities;

[Index(nameof(UserId))]
internal sealed class HomePageEntity
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    [MaxLength(64)] public string Name { get; set; } = string.Empty;

    public byte Ordinal { get; set; }

    public bool IsDefault { get; set; }

    public Guid? DefaultMixId { get; set; }
}
