using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.OfficialMirror.Infrastructure.Entities;

[Index(nameof(MixId), nameof(SongName), nameof(ChartType), nameof(Level), IsUnique = true)]
internal sealed class OfficialMissingChartEntity
{
    [Key] public int Id { get; set; }
    public Guid MixId { get; set; }
    [MaxLength(250)] public string SongName { get; set; } = string.Empty;
    [MaxLength(30)] public string ChartType { get; set; } = string.Empty;
    public int? Level { get; set; }
    public DateTimeOffset FirstIdentified { get; set; }
    public DateTimeOffset LastIdentified { get; set; }
}
