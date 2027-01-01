namespace ScoreTracker.Components;

public static class LibraryFiles
{
    public const string Folder = "_content/ScoreTracker.Components/";
    public const string MapScript = "lightmap.js";
    public const string LevelsScript = "levels.js";
    public const string FiltersScript = "filters.js";
    public const string MixBarScript = "mixbar.js";

    public static readonly IReadOnlyList<string> ScriptsWhereTheirPartIs = [MapScript, LevelsScript, FiltersScript, MixBarScript];

    public static readonly IReadOnlyList<string> Styles =
    [
        "tokens.css", "reset.css", "base.css", "game.css", "text.css", "layout.css", "press.css", "choices.css", "fields.css", "pickers.css", "overlays.css", "feedback.css",
        "lists.css", "graphs.css", "scores.css", "record.css", "charts.css", "chartlists.css", "folders.css", "chartpage.css", "chartdetails.css", "players.css", "progress.css", "events.css", "deck.css", "openboard.css", "lights.css", "shell.css", "lines.css", "skyline.css", "sessioncards.css", "levels.css", "filters.css", "status.css", "trails.css"
    ];

    public static readonly IReadOnlyList<string> Scripts =
    [
        "piu.js", "text.js", "layout.js", "press.js", "choices.js", "fields.js", "pickers.js", "overlays.js", "feedback.js", "lists.js", "graphs.js", "game.js", "charts.js", "chartlists.js", "chartdetails.js", "folders.js",
        "players.js", "record.js", "progress.js", "events.js", "deck.js", "openboard.js", "lights.js", "shell.js", "lines.js", "skyline.js", "status.js"
    ];
}
