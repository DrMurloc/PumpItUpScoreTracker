using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.OfficialMirror.Infrastructure.Entities
{
    [PrimaryKey(nameof(OfficialPlayerId), nameof(MixId))]
    internal sealed class OfficialHardmodeRatingEntity
    {
        public int OfficialPlayerId { get; set; }

        public Guid MixId { get; set; }

        public double Combined { get; set; }

        public double Singles { get; set; }

        public double Doubles { get; set; }

        public int ChartsHeld { get; set; }

        public int SinglesChartsHeld { get; set; }

        public int DoublesChartsHeld { get; set; }

        public DateTimeOffset ComputedAt { get; set; }
    }
}
