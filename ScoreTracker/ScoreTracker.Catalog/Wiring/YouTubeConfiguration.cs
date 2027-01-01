namespace ScoreTracker.Catalog.Wiring;

public sealed class YouTubeConfiguration
{
    public string? ApiKey { get; set; }

    public string BaseUrl { get; set; } = "https://youtube.googleapis.com";
}
