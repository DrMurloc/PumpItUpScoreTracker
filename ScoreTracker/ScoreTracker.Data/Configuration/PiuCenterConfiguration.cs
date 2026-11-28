namespace ScoreTracker.Data.Configuration
{
    public class PiuCenterConfiguration
    {
        public string BaseUrl { get; set; } = "https://www.piucenter.com";

        public int RequestDelayMs { get; set; } = 1000;
    }
}
