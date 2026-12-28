using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.Randomizer.Infrastructure.Entities
{
    [Index(nameof(DrawId))]
    internal sealed class RandomizerDrawCardEntity
    {
        [Key] public Guid PullId { get; set; }

        public Guid DrawId { get; set; }
        public Guid ChartId { get; set; }

        public int Order { get; set; }

        [Required] public string State { get; set; } = nameof(Contracts.DrawCardState.None);

        public int? Bucket { get; set; }

        public bool? IsKept { get; set; }
    }
}
