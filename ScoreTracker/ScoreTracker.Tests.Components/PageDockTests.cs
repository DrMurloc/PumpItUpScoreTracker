using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.Tests.Components.Randomizer;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.CommunityTools;
using ScoreTracker.Web.Pages.Tools;
using ScoreTracker.Web.Shared;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class PageDockTests : RandomizerTestBase
{
    private object?[] LastToldTheShell => JSInterop.Invocations["shell.setDockState"].Last().Arguments.ToArray();

    [Fact]
    [Trait("Verifies", "NAV-016")]
    public void WhatThePageDocksStandsInTheLayoutAndTheShellIsToldAlsoOnceItIsGone()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetRandomSettingsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyTournamentsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        ComponentFactories.AddStub<RecapPointer>();
        ComponentFactories.AddStub<DeletionNoticeHost>();
        ComponentFactories.AddStub<InterruptedImportPointer>();
        ComponentFactories.AddStub<CommunityToolsAnnouncement>();
        var layout = RenderComponent<MainLayout>();
        Assert.Empty(layout.FindAll(".page-dock"));
        Assert.Equal([false, false], LastToldTheShell);

        layout.SetParametersAndRender(p => p.Add(each => each.Body, page =>
        {
            page.OpenComponent<ChartRandomizer>(0);
            page.CloseComponent();
        }));

        Assert.Equal("Randomize", layout.Find(".page-dock .dock-cta").TextContent.Trim());
        Assert.Equal([true, false], LastToldTheShell);

        layout.SetParametersAndRender(p => p.Add(each => each.Body, (RenderFragment)(_ => { })));

        Assert.Empty(layout.FindAll(".page-dock"));
        Assert.Equal([false, false], LastToldTheShell);
    }
}
