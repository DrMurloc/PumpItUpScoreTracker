using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Http;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Navigation;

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
        _model = await Factory.BuildAsync(new ShellViewModel(CurrentUser.IsLoggedIn, CurrentUser.IsLoggedIn ? CurrentUser.User.Id : null,
            CurrentUser.User.ProfileImage.ToString(), mix, mix, false, [Tournament], Http.Request.Path, $"{Http.Request.Path}{Http.Request.QueryString}"));
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddMarkupContent(0, SiteAround.Head(_model.Shell.CurrentMix, "Panel"));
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
            """);
        builder.AddMarkupContent(4, SiteAround.Foot(Http, WhatBlazorHears));
    }
}
