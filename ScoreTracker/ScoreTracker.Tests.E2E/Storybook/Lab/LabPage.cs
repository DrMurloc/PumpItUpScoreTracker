using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

[Route("/Lab/{What}")]
public sealed class LabPage : ComponentBase
{
    private const string LikeTheSite = """
                                       <script src="_framework/blazor.web.js" autostart="false"></script>
                                       <script>Blazor.start({ circuit: { reconnectionOptions: { maxRetries: Number(new URLSearchParams(location.search).get('tries') ?? 200), retryIntervalMilliseconds: 150 } } });</script>
                                       </body></html>
                                       """;

    [Parameter]
    public string What { get; set; } = "";

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddMarkupContent(0, $"""
                                     <!DOCTYPE html>
                                     <html lang="en" data-mix="phoenix2"><head><meta charset="utf-8" /><meta name="viewport" content="width=device-width, initial-scale=1" /><base href="/" />
                                     <title>{What}</title><style>{Palettes.LibraryVariables} body { "{ margin: 0; background: var(--mix-bg) }" } main { "{ padding: 1rem }" }</style>
                                     {string.Concat(LibraryFiles.Styles.Select(file => $"<link rel=\"stylesheet\" href=\"{LibraryFiles.Folder}{file}\" />"))}
                                     </head><body data-enhance-nav="false">
                                     """);
        builder.AddContent(1, Draw.Box("main class=piu-page", What switch
        {
            "Plain" or "Twin" => Draw.Part<Shelf>(),
            "Live" => Draw.Live<Shelf>(),
            "Lines" => Draw.Part<Lines>(),
            "LiveLines" => Draw.Live<Lines>(),
            "LiveMarks" => Draw.Live<Marks>(),
            "LiveCharts" => Draw.Live<Charts>(),
            "Charts" => Draw.Part<Charts>(),
            "LiveGraphs" => Draw.Live<Graphs>(),
            "Graphs" => Draw.Part<Graphs>(),
            "LiveBoards" => Draw.Live<Boards>(),
            "Boards" => Draw.Part<Boards>(),
            "LiveFolders" => Draw.Live<Folders>(),
            "LiveBoxes" => Draw.Live<Boxes>(),
            "Boxes" => Draw.Part<Boxes>(),
            "LiveNumbers" => Draw.Live<Numbers>(),
            "LiveSearches" => Draw.Live<Searches>(),
            "LiveFiles" => Draw.Live<Files>(),
            "LiveForms" => Draw.Live<Forms>(),
            "LiveDeletions" => Draw.Live<Deletions>(),
            "LiveDiscards" => Draw.Live<Discards>(),
            "Times" => Draw.Part<Times>(),
            "Answers" => Draw.Part<Answers>(),
            "LiveAnswers" => Draw.Live<Answers>(),
            "Links" => Draw.Part<Links>(),
            "LiveLinks" => Draw.Live<Links>(),
            "Choices" => Draw.Part<Choices>(),
            "LiveChoices" => Draw.Live<Choices>(),
            "LiveWires" => Draw.Live<Wires>(),
            "Kinds" => Wires.EveryKind,
            "LongWords" => Wires.LongWords,
            "Lists" => Draw.Part<Lists>(),
            "LiveLists" => Draw.Live<Lists>(),
            "StillScores" => Draw.Part<StillScores>(),
            "LiveScores" => Draw.Live<Scores>(),
            "Picks" => Draw.Part<Picks>(),
            "LivePicks" => Draw.Live<Picks>(),
            "Decks" => Draw.Part<Decks>(),
            "LiveDecks" => Draw.Live<Decks>(),
            "OpenBoards" => Draw.Part<OpenBoards>(),
            "LiveOpenBoards" => Draw.Live<OpenBoards>(),
            "Lights" => Draw.Part<Lights>(),
            "LiveLights" => Draw.Live<Lights>(),
            "Towers" => Draw.Part<Towers>(),
            "TwentyFirst" => Draw.Part<Towers>(("OpensOn", 20)),
            "LiveTowers" => Draw.Live<Towers>(("IsLive", true)),
            "TheMost" => Draw.Part<Towers>(("Sessions", SampleSessions.TheMost)),
            "AllAtOnce" => Draw.Part<Towers>(("Sessions", SampleSessions.AllAtOnce)),
            "Map" => Draw.Part<Maps>(),
            "EveryState" => Draw.Part<Maps>(("Places", SampleMap.EveryState)),
            "LiveMap" => Draw.Live<Maps>(("IsLive", true)),
            "LiveLevels" => Draw.Live<Levels>(),
            "LiveSuggested" => Draw.Live<Levels>(("Look", Levels.Suggested)),
            "LiveNoneAskedFor" => Draw.Live<Levels>(("Look", Levels.NoneAskedFor)),
            "LiveFew" => Draw.Live<Levels>(("Look", Levels.Few)),
            "LiveSlim" => Draw.Live<Levels>(("Look", Levels.Slim)),
            "LiveGroups" => Draw.Live<Levels>(("Look", Levels.Groups)),
            "LiveArcade" => Draw.Live<Levels>(("Look", Levels.Arcade)),
            "LiveStubborn" => Draw.Live<Levels>(("Look", Levels.Stubborn)),
            "LiveSettles" => Draw.Live<Settles>(),
            "LiveFilters" => Draw.Live<Filters>(),
            "LiveFiltersS20" => Draw.Live<Filters>(("Starts", Filters.S20)),
            "LiveFiltersSlow" => Draw.Live<Filters>(("AnswersAfter", 200)),
            "LiveFiltersMap" => Draw.Live<Filters>(("Starts", Filters.WithAMap)),
            "LiveDraws" => Draw.Live<Draws>(),
            "LiveFilms" => Draw.Live<Films>(),
            "LiveRecords" => Draw.Live<Records>(),
            "LiveSavesInADialog" => Draw.Live<SavesInADialog>(),
            "LiveTalks" => Draw.Live<Talks>(),
            "LiveFirstWords" => Draw.Live<Talks>(("Needs", CommentNeeds.Rules | CommentNeeds.Private)),
            "LiveOnwards" => Draw.Live<Onwards>(),
            "ChartBeside" => Draw.Part<ChartBeside>(),
            "LiveWalks" => Draw.Live<Walks>(),
            "Steps" => Draw.Part<StepCharts>(),
            "LiveReport" => Draw.Live<Talks>(("FromAReport", true)),
            "Films" => Draw.Part<Films>(),
            "FilmThatPlays" => Draw.Part<ChartVideo>(("Song", SampleCharts.Odin.Song), ("Source", "https://www.youtube.com/embed/odin"), ("Plays", true)),
            _ => Draw.Part<Rows>()
        }));
        builder.AddContent(2, What is "LiveFilters" or "LiveFiltersMap" or "LiveLevels" or "LiveTowers" or "Answers" or "LiveAnswers" or "LiveChoices" or "LiveScores" or "LiveLights" or "LiveMap" or "LiveNumbers" or "LiveSearches" or "LiveFiles" or "LiveForms" or "LiveDeletions" or "LiveDiscards" or "LiveWires" or "LiveLists" ? Draw.Part<ReconnectCard>() : Draw.Html("""<div id="components-reconnect-modal"></div>"""));
        builder.AddMarkupContent(3, $"""{string.Concat(LibraryFiles.Scripts.Select(file => $"<script src=\"{LibraryFiles.Folder}{file}\"></script>"))}{LikeTheSite}""");
    }
}
