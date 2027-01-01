namespace ScoreTracker.Catalog.Wiring;

public sealed class StepFilesConfiguration
{
    public string? GitHubToken { get; set; }

    public string GitHubAddress { get; set; } = "https://api.github.com";

    public TimeSpan BetweenQuestions { get; set; } = TimeSpan.FromMinutes(1);
}
