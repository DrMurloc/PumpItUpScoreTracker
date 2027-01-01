namespace ScoreTracker.Catalog.Domain.StepReleases;

internal sealed class GitHubIsBusyException(DateTimeOffset? until)
    : Exception($"GitHub answers only so many questions an hour, and this hour’s are used up. Try again {(until is { } at ? $"after {at.UtcDateTime:HH:mm} UTC" : "in an hour")}.");
