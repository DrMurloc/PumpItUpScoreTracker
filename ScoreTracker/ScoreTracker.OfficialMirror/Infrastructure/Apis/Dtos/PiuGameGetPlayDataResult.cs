namespace ScoreTracker.OfficialMirror.Infrastructure.Apis.Dtos
{
    internal sealed class PiuGameGetPlayDataResult
    {
        public string Bucket { get; set; } = string.Empty;

        public int Passes { get; set; }

        public int? CatalogTotal { get; set; }

        public IReadOnlyDictionary<string, int> GradeCounts { get; set; } = new Dictionary<string, int>();

        public IReadOnlyDictionary<string, int> PlateCounts { get; set; } = new Dictionary<string, int>();

        public string[] Buckets { get; set; } = Array.Empty<string>();
    }
}
