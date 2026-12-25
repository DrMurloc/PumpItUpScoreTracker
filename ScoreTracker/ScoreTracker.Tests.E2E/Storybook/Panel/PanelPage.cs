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
    private const string WhatBlazorHears = """
        <script>window.stepsHeard = 0; addEventListener('popstate', () => { stepsHeard += 1; });</script>
        """;

    private const string LikeTheSite = """
        <div id="components-reconnect-modal"></div>
        <script src="_framework/blazor.web.js" autostart="false"></script>
        <script>Blazor.start({ circuit: { reconnectionOptions: { maxRetries: 200, retryIntervalMilliseconds: 150 } } });</script>
        <script src="js/credential-storage.js"></script>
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
        builder.OpenComponent<PanelShell>(1);
        builder.AddComponentParameter(2, nameof(PanelShell.Model), _model);
        builder.CloseComponent();
        builder.AddMarkupContent(3, $"""
            <main class="shell-main" style="height:200rem;padding-inline:1rem">
              <h1 style="font-size:1rem">{Http.Request.Path}</h1><p><input id="own" aria-label="A box of the page" /></p>
              <p><a id="link" href="/TierLists/Single/21">Another page</a> <a id="here" href="{Http.Request.Path}{Http.Request.QueryString}#own">Here</a>
              <a id="file" href="/Search/Songs/phoenix-2/x" download>A file</a></p>
              <span onclick="shell.openSearch()"><button id="find" type="button">Find a chart</button></span>
            </main>
            {string.Concat(new[] { "site-search", "shell-recents", "shell-tally", "shell-panel" }.Select(name => Script($"js/{name}.js")))}
            {string.Concat(LibraryFiles.Scripts.Select(file => Script(LibraryFiles.Folder + file)))}
            {WhatBlazorHears}
            {(Http.Request.Query.ContainsKey("connects") ? LikeTheSite : "")}
            {Script("js/page-dock.js")}
            </body></html>
            """);
    }

    private static string Script(string file)
    {
        return $"<script src=\"{file}\"></script>";
    }

    private static string Stylesheet(string file)
    {
        return $"<link rel=\"stylesheet\" href=\"{file}\" />";
    }
}
