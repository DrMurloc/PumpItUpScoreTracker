using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Infrastructure.Apis.Dtos
{
    internal sealed class PiuGameGetPumbilityResult
    {
        public double Total { get; set; }
        public Entry[] Entries { get; set; } = Array.Empty<Entry>();

        public int? BadgeIndex { get; set; }

        public Uri? BadgeImageUrl { get; set; }

        internal sealed class Entry
        {
            public string SongName { get; set; } = string.Empty;
            public ChartType ChartType { get; set; }
            public int Level { get; set; }

            public double Value { get; set; }

            public PhoenixLetterGrade? Grade { get; set; }
            public PhoenixPlate? Plate { get; set; }
        }
    }
}
