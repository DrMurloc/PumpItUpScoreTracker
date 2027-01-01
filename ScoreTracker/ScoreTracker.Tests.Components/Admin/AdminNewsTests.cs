using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Components;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Web.Pages.Admin.Parts;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed class AdminNewsTests : AdminTestBase
{
    private PartAtAGlanceOf At(string part) => News.AtAGlance().Parts.Where(each => each.Name == part).Select(each => new PartAtAGlanceOf(each.Condition == Condition.Broken, each.Waiting)).Single();

    private sealed record PartAtAGlanceOf(bool IsBroken, int Waiting);

    [Fact]
    [Trait("Verifies", "NAV-030")]
    public void WithNothingHeldThereIsNoLineNoMarkNoNumberAndNoDot()
    {
        News.Hear(Run("rollup-season-stats", Now));

        var all = News.AtAGlance();

        Assert.Equal((null, Condition.Plain), (all.InOneLine, all.Condition));
        Assert.Equal(AdminParts.All.Select(part => part.Name), all.Parts.Select(part => part.Name));
        Assert.All(all.Parts, part => Assert.Equal((false, 0), (part.Condition != Condition.Plain, part.Waiting)));
    }

    [Fact]
    [Trait("Verifies", "NAV-030")]
    public void ACrashIsKnownWithoutAnybodyOpeningAnAdminPageAndGoesWhenItHasWorkedSince()
    {
        News.Hear(Run("rollup-season-stats", Now.AddMinutes(-2), RunOutcome.Crashed, error: "boom"));
        Assert.Equal(("Season ratings crashed", Condition.Broken), (News.AtAGlance().InOneLine, News.AtAGlance().Condition));
        Assert.True(At("Ratings").IsBroken);

        News.Hear(Run("process-pass-tier-list", Now.AddMinutes(-1), RunOutcome.Crashed, error: "boom"));
        News.Hear(Run("ScoreTracker.Example.Consumer", Now, RunOutcome.Crashed, RunKind.OnItsOwn, "boom"));
        Assert.Equal("Pass tier lists crashed, and 1 more", News.AtAGlance().InOneLine);

        News.Hear(Run("rollup-season-stats", Now.AddMinutes(-3)));
        Assert.True(At("Ratings").IsBroken);
        News.Hear(Run("rollup-season-stats", Now));
        Assert.Equal((false, "Pass tier lists crashed"), (At("Ratings").IsBroken, News.AtAGlance().InOneLine));
    }

    [Fact]
    [Trait("Verifies", "NAV-030")]
    public void WhatAnAdminPageReadIsHeldForEveryOtherPage()
    {
        (Names, Tools) = (5, 1);
        GivenRun(Run("Backfill max combos", Now, kind: RunKind.Press), isHidden: true);
        GivenRun(Run("Backfill stage break causes", Now, kind: RunKind.Press), isHidden: true);
        Open<AdminHome>("/Admin");

        Assert.Equal("All fine, 2 waiting", News.AtAGlance().InOneLine);
        Assert.Equal((1, 1, 0), (At("Charts").Waiting, At("Tools").Waiting, At("Imports").Waiting));

        (Names, Tools) = (0, 0);
        Open<PartPage>("/Admin/Charts", ("Part", "Charts"));
        Assert.Equal("All fine, 1 waiting", News.AtAGlance().InOneLine);
        Open<PartPage>("/Admin/Tools", ("Part", "Tools"));
        Assert.Equal("All fine", News.AtAGlance().InOneLine);
    }

    [Fact]
    [Trait("Verifies", "NAV-030")]
    public async Task AnOpenPageTellsTheMenuEachTimeWhatItReadHasChanged()
    {
        var said = new List<string?>();
        using var menu = Hub.Subscribe<AdminNewsChanged>(UiTopics.AdminNews, _ =>
        {
            said.Add(News.AtAGlance().InOneLine);
            return Task.CompletedTask;
        });
        GivenRun(Run("rollup-season-stats", Now.AddHours(-1), RunOutcome.Crashed, error: "boom"));

        Open<AdminHome>("/Admin");
        Assert.Equal("Season ratings crashed", said[^1]);

        var fine = Run("rollup-season-stats", Now);
        News.Hear(fine);
        Runs.Clear();
        await HearAsync(fine);
        Assert.StartsWith("All fine", said[^1]);
    }

    [Fact]
    [Trait("Verifies", "NAV-030")]
    public void WhatTheDatabaseTakesIsMarkedRedAndWhatTheMaintainerKnowsIsNotMarkedAtAll()
    {
        Telemetry = Measured((ago, hour) => ago == 1 ? hour with { Timeouts = 16 } : hour);
        ToolsInUse.Add(Tool("Slow Ledger", day: _ => Sent(10, 9)));
        GivenRun(Run("rollup-season-stats", Now.AddHours(-4), RunOutcome.Crashed, error: ATimeout));
        Open<AdminHome>("/Admin");

        Assert.Equal(("The database is too slow, and 1 more", Condition.Broken), (News.AtAGlance().InOneLine, News.AtAGlance().Condition));
        Assert.Equal(["Ratings", "Tools", "The site"], News.AtAGlance().Parts.Where(part => part.Condition != Condition.Plain).Select(part => part.Name));

        (Telemetry, Runs[0]) = (Measured(), new LastRunRecord(Run("rollup-season-stats", Now), 0, null, false));
        PutAway.Add(new PutAwayRecord($"tool:{ToolsInUse[0].Id}", Now, .9));
        Open<AdminHome>("/Admin");

        Assert.Equal(("All fine, 2 waiting", Condition.Plain), (News.AtAGlance().InOneLine, News.AtAGlance().Condition));
        Assert.All(News.AtAGlance().Parts, part => Assert.Equal(Condition.Plain, part.Condition));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    [Trait("Verifies", "NAV-030")]
    public void WhenAzureDoesNotAnswerTheLineSaysSoAndUntilItDoesThereIsNone()
    {
        var answer = new TaskCompletionSource<TelemetryRecord?>();
        Azure = () => answer.Task;
        Open<AdminHome>("/Admin");
        Assert.Null(News.AtAGlance().InOneLine);

        Azure = () => Task.FromResult<TelemetryRecord?>(null);
        Open<AdminHome>("/Admin");
        Assert.Equal(("Azure isn’t answering", Condition.Plain), (News.AtAGlance().InOneLine, News.AtAGlance().Condition));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    [Trait("Verifies", "NAV-030")]
    public void WhatAzureSaidHoursAgoIsNotKnownAnyMore()
    {
        Telemetry = Measured((ago, hour) => ago == 1 ? hour with { Timeouts = 16 } : hour);
        Open<AdminHome>("/Admin");
        Assert.Equal(("The database is too slow", Condition.Broken), (News.AtAGlance().InOneLine, News.AtAGlance().Condition));

        Clock = Now.AddHours(3);
        Assert.Null(News.AtAGlance().InOneLine);

        News.Hear(Run("rollup-season-stats", Clock, RunOutcome.Crashed, error: "boom"));
        Assert.Equal("Season ratings crashed", News.AtAGlance().InOneLine);
    }

    [Fact]
    [Trait("Verifies", "NAV-030")]
    public void NobodySaysThatAllIsFineBeforeEveryPartWasCounted()
    {
        (Names, Tools) = (5, 1);

        Open<PartPage>("/Admin/Events", ("Part", "Events"));
        Assert.Null(News.AtAGlance().InOneLine);

        Open<PartPage>("/Admin/Charts", ("Part", "Charts"));
        Assert.Equal((null, 1), (News.AtAGlance().InOneLine, At("Charts").Waiting));
        foreach (var part in AdminParts.All) Open<PartPage>(part.Href, ("Part", part.Id));
        Assert.Equal("All fine, 4 waiting", News.AtAGlance().InOneLine);
    }

    private async Task<string[]> SaidAtAsync(string address, RunRecord run)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        var news = RenderComponent<PressNews>();
        await HearAsync(run);
        var said = JSInterop.Invocations.Where(call => call.Identifier == "PIU.toast").Select(call => $"{call.Arguments[1]}").ToArray();
        news.Instance.Dispose();
        return said;
    }

    [Theory]
    [InlineData("/Admin/Events")]
    [InlineData("/Admin/Toggles")]
    [InlineData("/Admin/Ratings/roll-season")]
    [Trait("Verifies", "ADMIN-011")]
    public async Task APressThatEndsWhileTheMaintainerIsElsewhereIsSaidThere(string address)
    {
        var said = await SaidAtAsync(address, Run("Re-price Rise ratings", Now, kind: RunKind.Press));

        Assert.Contains("Re-price Rise ratings finished", Assert.Single(said));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-011")]
    public async Task OneThatCrashedSaysAfterHowLong()
    {
        Assert.Contains("Pass tier lists crashed after 30 s", Assert.Single(await SaidAtAsync("/Admin/Events", Run("process-pass-tier-list", Now, RunOutcome.Crashed, RunKind.Press, ATimeout, 30))));
    }

    [Theory]
    [InlineData("/Admin", RunKind.Press)]
    [InlineData("/Admin/ratings", RunKind.Press)]
    [InlineData("/Admin/Events", RunKind.Job)]
    [Trait("Verifies", "ADMIN-011")]
    public async Task WhereItsLineStandsOrWhenNobodyPressedNothingIsSaid(string address, RunKind kind)
    {
        Assert.Empty(await SaidAtAsync(address, Run(kind == RunKind.Press ? "Re-price Rise ratings" : "rollup-season-stats", Now, kind: kind)));
    }
}
