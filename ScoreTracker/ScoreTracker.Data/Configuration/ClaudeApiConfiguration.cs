namespace ScoreTracker.Data.Configuration
{
    public sealed class ClaudeApiConfiguration
    {
        public string ApiKey { get; set; } = string.Empty;

        public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
    }
}
