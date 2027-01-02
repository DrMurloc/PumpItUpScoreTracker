using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.Storybook;
using ScoreTracker.Tests.E2E.Storybook.Site;
using ScoreTracker.Web.Components.ChartDetails;
using ScoreTracker.Web.Components.ChartList;
using ScoreTracker.Web.Components.Songs;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

[Route("/Lab/{What}")]
[Route("/Lab/{What}/Match/{Match}")]
public sealed class LabPage : ComponentBase
{
    private const string LikeTheSite = """
                                       <script src="_framework/blazor.web.js" autostart="false"></script>
                                       <script>Blazor.start({ circuit: { reconnectionOptions: { maxRetries: Number(new URLSearchParams(location.search).get('tries') ?? 200), retryIntervalMilliseconds: 150 } } });</script>
                                       </body></html>
                                       """;

    private const string TheSitesOwnCard = """
                                                 <link rel="stylesheet" href="css/site.css" />
                                                 <div id="components-reconnect-modal" aria-live="assertive"><div class="reconnect-card">
                                                 <div class="reconnect-state reconnect-on-show"><p class="reconnect-title">Reconnecting…</p><span id="components-reconnect-current-attempt"></span></div>
                                                 <div class="reconnect-state reconnect-on-failed"><p class="reconnect-title">Couldn't reconnect.</p><button type="button" class="reconnect-btn" onclick="Blazor.reconnect().then(ok => ok || Blazor.resumeCircuit())">Try again</button></div>
                                                 </div></div>
                                                 """;

    private const string TheSitesOwnStart = """
                                            <script src="_framework/blazor.web.js" autostart="false"></script>
                                            <script src="js/reconnect.js"></script>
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
            "LiveMixBar" => Draw.Live<MixBars>(),
            "LiveAsking" => Draw.Live<Asking>(),
            "QuickInNineLanguages" => Draw.Part<QuickInNineLanguages>(),
            "LiveCharts" => Draw.Live<Charts>(),
            "Charts" => Draw.Part<Charts>(),
            "LiveGraphs" => Draw.Live<Graphs>(),
            "Graphs" => Draw.Part<Graphs>(),
            "LiveBoards" => Draw.Live<Boards>(),
            "Boards" => Draw.Part<Boards>(),
            "LiveFolders" => Draw.Live<Folders>(),
            "LiveBoxes" => Draw.Live<Boxes>(),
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
            "LiveStatuses" => Draw.Live<Statuses>(),
            "Kinds" => Wires.EveryKind,
            "Lists" => Draw.Part<Lists>(),
            "LiveLists" => Draw.Live<Lists>(),
            "StillScores" => Draw.Part<StillScores>(),
            "LiveScores" => Draw.Live<Scores>(),
            "LivePicks" => Draw.Live<Picks>(),
            "Decks" => Draw.Part<Decks>(),
            "LiveDecks" => Draw.Live<Decks>(),
            "OpenBoards" => Draw.Part<OpenBoards>(),
            "LiveOpenBoards" => Draw.Live<OpenBoards>(),
            "Lights" => Draw.Part<Lights>(),
            "Everybody" => Draw.Part<FaceField<FieldPlayer>>(("id", "faces"), ("Players", Enumerable.Range(1, 250).Select(at => new FieldPlayer(new PlayerCard($"Player{at:000}")) { Played = Light.Bright }).ToArray())),
            "LiveLights" => Draw.Live<Lights>(),
            "Towers" => Draw.Part<Towers>(),
            "TwentyFirst" => Draw.Part<Towers>(("OpensOn", 20)),
            "LiveTowers" => Draw.Live<Towers>(("IsLive", true)),
            "LiveFirstImport" => Draw.Live<Towers>(("IsLive", true), ("AreAllAtOnce", true)),
            "TheMost" => Draw.Part<Towers>(("Sessions", SampleSessions.TheMost)),
            "AllAtOnce" => Draw.Part<Towers>(("Sessions", SampleSessions.AllAtOnce)),
            "Map" => Draw.Part<Maps>(),
            "EveryState" => Draw.Part<Maps>(("Places", SampleMap.EveryState)),
            "LiveMap" => Draw.Live<Maps>(("IsLive", true)),
            "LiveLevels" => Draw.Live<Levels>(),
            "LiveSuggested" => Draw.Live<Levels>(("Look", Levels.Suggested)),
            "LiveFew" => Draw.Live<Levels>(("Look", Levels.Few)),
            "LiveOptional" => Draw.Live<Levels>(("Look", Levels.Optional)),
            "LiveSlim" => Draw.Live<Levels>(("Look", Levels.Slim)),
            "LiveGroups" => Draw.Live<Levels>(("Look", Levels.Groups)),
            "LiveArcade" => Draw.Live<Levels>(("Look", Levels.Arcade)),
            "LiveStubborn" => Draw.Live<Levels>(("Look", Levels.Stubborn)),
            "LiveSettles" => Draw.Live<Settles>(),
            "LiveFilters" => Draw.Live<Filters>(),
            "LiveFiltersS20" => Draw.Live<Filters>(("Starts", Filters.S20)),
            "LiveFiltersMap" => Draw.Live<Filters>(("Starts", Filters.WithAMap)),
            "LiveDraws" => Draw.Live<Draws>(),
            "LiveAccount" => Draw.Live<Accounts>(),
            "LiveTool" => Draw.Live<Tools>(),
            "LiveReviews" => Draw.Live<Reviews>(),
            "LiveDashboard" => Draw.All(Draw.Html("""<script src="js/dashboard-grid.js"></script>"""), Draw.Live<Dashboards>()),
            "LiveDownload" => Draw.Live<Downloads>(),
            "LiveUnknownLink" => Draw.Live<UnknownLinks>(),
            "LiveCrew" => Draw.Live<Crews>(),
            "LiveCrewMap" => Draw.Live<CrewMap>(),
            "Nights" => Draw.Part<Nights>(),
            "ChartList" => Draw.Part<FirstChartList>(),
            "Song" => Draw.Part<ASong>(("Address", "slam")),
            "Mix" => Draw.Part<AMix>(("Address", "phoenix-2")),
            "Mixes" => Draw.Part<ListOfMixes>(),
            "SongArtist" => Draw.Part<ASongArtist>(("Address", "banya")),
            "StepArtist" => Draw.Part<AStepArtist>(("Address", "nimgo")),
            "StepArtists" => Draw.Part<FirstChartList>(("Of", ScoreTracker.Catalog.Contracts.Listed.StepArtists)),
            "OldSongs" => Draw.All(Draw.Part<SongTrails>(("Charts", MadeUpSongPages.FromTheLastMixesBeforeExceed), ("Mix", ScoreTracker.SharedKernel.Enums.MixEnum.Phoenix2)), Draw.Part<SongTrails>(("Charts", SampleTrails.Slam), ("Mix", ScoreTracker.SharedKernel.Enums.MixEnum.XX))),
            "LiveRankings" => Draw.Part<Rankings>(),
            "LivePlainList" => Draw.Part<PlainLists>(),
            "LivePlainListOfTiers" => Draw.Part<PlainLists>(("Look", ListLook.OfTiers)),
            "LivePlainListOfMixChanges" => Draw.Part<PlainLists>(("Look", ListLook.OfMixChanges)),
            "LivePlainListToTheEnd" => Draw.Part<PlainLists>(("GivesWayAtItsEnd", true)),
            "Calculator" => Draw.Part<Calculators>(),
            "LiveRandomizer" => Draw.Live<Randomizers>(),
            "LiveFilterDrawer" => Draw.Live<FilterDrawers>(),
            "LiveWatchedDraw" => Draw.Live<WatchedDraws>(),
            "LiveBracket" => Draw.Live<Brackets>(),
            "NightsThenLive" or "LiveNights" => Draw.Part<Nights>(("IsLive", true)),
            "LiveFilms" => Draw.Live<Films>(),
            "LiveRecords" => Draw.Live<Records>(),
            "LiveSavesInADialog" or "LiveDropped" => Draw.Live<SavesInADialog>(),
            "LiveTalks" => Draw.Live<Talks>(),
            "LiveFirstWords" => Draw.Live<Talks>(("Needs", CommentNeeds.Rules | CommentNeeds.Private)),
            "LiveFirstWordsInDetails" => Draw.Live<Talks>(("Needs", CommentNeeds.Rules | CommentNeeds.Private), ("InChartDetails", true)),
            "StepsRules" => Draw.All(Draw.Part<StepsStyles>(), Draw.Box("div class=cd-steps", Draw.Box("div class=sc-panel", Draw.All(Draw.Html("""<div class="sc-panel-head"><div class="sc-scope-menu" style="position:absolute"><button type="button">Public</button></div></div>"""),
                Draw.Box("div class=room", Draw.Part<CommentRules>(("Needs", CommentNeeds.Rules | CommentNeeds.Private))))))),
            "LiveOnwards" => Draw.Live<Onwards>(),
            "ChartBeside" => Draw.Part<ChartBeside>(),
            "LiveWalks" => Draw.Live<Walks>(),
            "Steps" => Draw.Part<StepCharts>(),
            "LiveReport" => Draw.Live<Talks>(("FromAReport", true)),
            "Films" => Draw.Part<Films>(),
            "DetailsWords" => Draw.Part<DetailsWords>(),
            "DetailsOnItsSide" => Draw.Part<DetailsOnItsSide>(),
            "Life" => Draw.Part<ChartLife>(("Chart", SampleCharts.IoliteSky), ("Events", SampleLives.BackAgain)),
            "FilmThatPlays" => Draw.Part<ChartVideo>(("Song", SampleCharts.Odin.Song), ("Source", "https://www.youtube.com/embed/odin"), ("Plays", true)),
            _ => Draw.Part<Rows>()
        }));
        builder.AddContent(2, What is "LiveBoxes" or "LiveFilters" or "LiveFiltersMap" or "LiveLevels" or "LiveTowers" or "Answers" or "LiveAnswers" or "LiveChoices" or "LiveScores" or "LiveLights" or "LiveMap" or "LiveNumbers" or "LiveSearches" or "LiveFiles" or "LiveForms" or "LiveDeletions" or "LiveDiscards" or "LiveWires" or "LiveLists" or "LiveTool" ? Draw.Part<ReconnectCard>() : Draw.Html(What is "LiveAccount" or "LiveDropped" ? TheSitesOwnCard : """<div id="components-reconnect-modal"></div>"""));
        builder.AddMarkupContent(3, $"""{string.Concat(LibraryFiles.Scripts.Select(file => $"<script src=\"{LibraryFiles.Folder}{file}\"></script>"))}{(What is "LiveAccount" or "LiveDropped" or "ChartList" or "StepArtists" or "Song" or "SongArtist" or "StepArtist" or "Mix" ? TheSitesOwnStart : LikeTheSite)}""");
    }
}
