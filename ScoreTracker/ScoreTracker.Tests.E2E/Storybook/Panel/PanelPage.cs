using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Http;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Navigation;
using ScoreTracker.Web.Services.Theming;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

[Route("/Panel")]
[Route("/TierLists")]
[Route("/TierLists/{Side}/{Level}")]
[Route("/Titles")]
[Route("/Pumbility")]
[Route("/WeeklyCharts")]
[Route("/Charts")]
[Route("/Community/Leaderboard")]
[Route("/Communities/Invite/{Code}")]
public sealed class PanelPage : ComponentBase
{
    private const string Shell = """
        <script>window.shell = { openSearch() { window.askedTheOldShell = true; }, setImportPulse(isRunning) { window.isImporting = isRunning; } };</script>
        """;

    private static readonly TournamentRecord Tournament = new(Guid.Parse("77777777-7777-7777-7777-777777777777"), "Friday Bracket", 8,
        TournamentType.Match, "Remote", true, null, null, null, false);

    private PanelModel _model = null!;

    [CascadingParameter]
    private HttpContext Http { get; set; } = null!;

    [Inject]
    private PanelModelFactory Factory { get; set; } = null!;

    [Inject]
    private ICurrentUserAccessor CurrentUser { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        var mix = MadeUpSite.MixOf(Http.Request.Query["mix"]);
        _model = await Factory.BuildAsync(new ShellViewModel(CurrentUser.IsLoggedIn, CurrentUser.IsLoggedIn ? CurrentUser.User.Id : null, "PlayerOne (PLAYERONE)",
            CurrentUser.User.ProfileImage.ToString(), mix, mix, false, [Tournament], Http.Request.Path, $"{Http.Request.Path}{Http.Request.QueryString}"));
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var mix = _model.Shell.CurrentMix;
        builder.AddMarkupContent(0, $"""
            <!DOCTYPE html>
            <html lang="{CultureInfo.CurrentUICulture.TwoLetterISOLanguageName}"><head><meta charset="utf-8" /><meta name="viewport" content="width=device-width, initial-scale=1" /><base href="/" />
            <title>Panel</title>
            <link href="https://fonts.googleapis.com/css?family=Roboto:300,400,500,700&display=swap" rel="stylesheet" />
            {string.Concat(new[] { "_content/MudBlazor/MudBlazor.min.css", "css/site.css" }.Select(Stylesheet))}
            <style>{Palettes.LibraryVariables}</style>
            {string.Concat(LibraryFiles.Styles.Select(file => LibraryFiles.Folder + file).Append("css/shell-panel.css").Select(Stylesheet))}
            <style>{MixThemes.CssVariablesFor(mix)}</style>
            {MudBlazorBeside.BodyOfTheSite}
            </head><body class="{MixThemes.CssClassFor(mix)}">
            """);
        builder.OpenComponent<PanelBar>(1);
        builder.AddComponentParameter(2, nameof(PanelBar.Model), _model);
        builder.CloseComponent();
        builder.AddMarkupContent(3, $"""
            <main class="shell-main" style="height:200rem;padding-inline:1rem">
              <h1>{Http.Request.Path}</h1><p><input id="own" aria-label="A box of the page" /></p>
              <p><a id="link" href="/TierLists/Single/21">Another page</a> <a id="here" href="{Http.Request.Path}{Http.Request.QueryString}#own">Here</a>
              <a id="file" href="/Search/Songs/phoenix-2/x" download>A file</a></p>
              <span onclick="shell.openSearch()"><button id="find" type="button">Find a chart</button></span>
            </main>
            {Shell}
            {string.Concat(LibraryFiles.Scripts.Select(file => LibraryFiles.Folder + file).Concat(["js/site-search.js", "js/shell-recents.js", "js/shell-panel.js"]).Select(file => $"<script src=\"{file}\"></script>"))}
            </body></html>
            """);
    }

    private static string Stylesheet(string file)
    {
        return $"<link rel=\"stylesheet\" href=\"{file}\" />";
    }
}
