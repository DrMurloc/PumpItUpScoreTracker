using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Infrastructure.Apis.Dtos
{
    internal sealed class PiuGameGetPlayLogResult
    {
        public Entry[] Entries { get; set; } = Array.Empty<Entry>();

        public int MaxPage { get; set; } = 1;

        internal sealed class Entry
        {
            public string SongName { get; set; } = string.Empty;
            public ChartType ChartType { get; set; }
            public int Level { get; set; }
        }
    }
}
