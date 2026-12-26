namespace ScoreTracker.Tests.E2E.Storybook;

public sealed record Visit(Opening Opening, string? Press = null, bool LosesItsPictures = false);

public sealed record Findings(IReadOnlyList<string> Wrong, IReadOnlyList<string> Moved, IReadOnlyList<string> Silent)
{
    public static Findings Of(Exception problem)
    {
        string[] said = [$"nobody could look at it: {problem.Message}"];
        return new Findings(said, said, said);
    }
}
