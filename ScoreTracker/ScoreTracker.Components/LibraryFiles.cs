namespace ScoreTracker.Components;

public static class LibraryFiles
{
    public const string Folder = "_content/ScoreTracker.Components/";

    public static readonly IReadOnlyList<string> Styles =
    [
        "tokens.css", "reset.css", "base.css", "game.css", "text.css", "layout.css", "press.css", "overlays.css", "feedback.css",
        "lists.css", "scores.css", "charts.css", "chartpage.css", "players.css", "progress.css"
    ];

    public static readonly IReadOnlyList<string> Scripts = ["piu.js", "text.js", "layout.js", "press.js", "overlays.js", "feedback.js", "game.js", "charts.js"];
}
