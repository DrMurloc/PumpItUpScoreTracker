using System.Linq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Web.Pages.Admin.Parts;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed class FindsTests
{
    private readonly AllThatCanBeFound _all = new([new ToolInBriefRecord("Slow Ledger", "Keeps a diary of every session."), new ToolInBriefRecord("Quiet One", null)], [], [], DateTimeOffset.UnixEpoch);

    private Find First(string typed) => _all.Find(typed)!.All[0];

    public static TheoryData<string, string> ByTheOldName => new()
    {
        { "Clear Cache", "Clear the chart cache" }, { "Cycle all credential keys", "Make every saved PIUGAME password useless" }, { "Lock User", "Lock or unlock a player" }, { "Update Chart", "Change a chart’s video" },
        { "Re-price Rise ratings", "Re-price Rise ratings" }, { "Remove Dismiss", "Answer reported comments" },
        { "Re-translate everything", "Translate everything again" }, { "Retry failed", "Try failed translations again" }, { "Bulk Add Charts", "Bulk Add Charts" }, { "Ban maker", "Ban a maker" }, { "Approve, Reject", "Approve or turn down a tool" },
        { "Finish run", "Finish a week that failed at the end" }, { "Rebuild weekly highlights", "Work the weekly highlights out again" }, { "Accept - merge history", "Settle who changed their tag" }, { "Resolve", "Tick off charts the import couldn’t find" },
        { "Upload PIU Center Snapshot", "Load step charts from a file" }, { "Bind Selected Chart", "Match PIU Center names to charts" }, { "Backfill seasons", "Count what a new season missed" }, { "Dark, Semi-Dark, Live", "Turn a feature on or off" },
        { "Open score batches", "Scores waiting to be announced" }, { "Flush Stuck Score Batches", "Run Stuck scores now" }, { "Rebuild Rise PUMBILITY tier lists", "Run PUMBILITY tier lists now" }, { "Rebuild Hardmode charts", "Run Hardmode charts now" },
        { "Drain now", "Run Send translations now" }, { "Run import now", "Run Official boards now" }, { "Roll up supplemented leaderboards", "Run PIU Scores players on the official boards now" },
        { "Roll now", "Run Season change now" }, { "Process Weekly Charts", "Run Weekly Charts now" }, { "job dashboard", "Job dashboard" }
    };

    [Theory]
    [MemberData(nameof(ByTheOldName))]
    [Trait("Verifies", "ADMIN-020")]
    public void AButtonIsFoundByTheNameItHadBefore(string typed, string name) => Assert.Equal(name, First(typed).Name);

    [Fact]
    [Trait("Verifies", "ADMIN-020")]
    public void EveryButtonAndEveryJobIsTheFirstFindForItsOwnName()
    {
        var names = AdminParts.All.SelectMany(part => part.Buttons.Where(button => !button.IsNamedAfterItsMix).Select(button => button.Name).Concat(part.Jobs.Select(job => job.Name))).ToArray();

        Assert.True(names.Length > 40);
        Assert.All(names, name => Assert.Contains(name, _all.Find(name)!.Shown.Select(find => find.Name)));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-020")]
    public void AFindInTheNameComesBeforeOneInTheOldNameAndThatBeforeOneAnywhereElse()
    {
        var finds = _all.Find("weekly")!;

        Assert.Equal("Work the weekly highlights out again", finds.All[0].Name);
        Assert.Contains(finds.All, find => find.Name == "Official Leaderboards");
        Assert.True(finds.All.ToList().FindIndex(find => find.Name == "Weekly Charts") < finds.All.ToList().FindIndex(find => find.Name == "Official Leaderboards"));
        Assert.Equal((finds.All.Count, 0), (finds.Shown.Count, finds.More));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-020")]
    public void SevenShowAndTheRestIsCounted()
    {
        var finds = _all.Find("the")!;

        Assert.True(finds.All.Count > 7);
        Assert.Equal((7, finds.All.Count - 7), (finds.Shown.Count, finds.More));
    }

    [Theory]
    [InlineData("slow ledger", FindKind.Tool, "/Admin/CommunityTools")]
    [InlineData("account page", FindKind.Feature, "/Admin/Toggles")]
    [InlineData("am.pass", FindKind.Server, "/Admin?see=am-pass")]
    [InlineData("calculate-chart-letter-difficulties", FindKind.Job, "/Admin/TierLists/calculate-chart-letter-difficulties")]
    [InlineData("re-price rise arcade", FindKind.Button, "/Admin/Ratings?do=reprice&mix=RiseArcade")]
    [InlineData("cycle CREDENTIAL", FindKind.Button, "/Admin/Players?do=cycle-keys")]
    [InlineData("roll now", FindKind.Button, "/Admin/Ratings?do=roll-season")]
    [Trait("Verifies", "ADMIN-020")]
    public void WhatIsFoundLeadsThere(string typed, FindKind kind, string href) => Assert.Equal((kind, href), (First(typed).Kind, First(typed).Href));

    [Theory]
    [InlineData("rebuild latest sessions", "New scores announce themselves")]
    [InlineData("backfill highlights", "a table that’s empty now")]
    [InlineData("backfill max combos", "New scores do this by themselves")]
    [InlineData("stage break causes", "It did what it was for")]
    [InlineData("rebuild phoenix speed tier list", "Every step chart release rebuilds it")]
    [InlineData("rebuild speed", "Every step chart release rebuilds it")]
    [InlineData("reprocess step files", "Loading a step chart release does the same")]
    [InlineData("run piu center crawl", "Step chart releases bring the analysis now")]
    [InlineData("popularity", "deleted the old ranking first")]
    [Trait("Verifies", "ADMIN-021")]
    public void AButtonThatWentSaysWhyAndLeadsNowhere(string typed, string why)
    {
        var gone = _all.Find(typed)!.All.Single(find => find.Kind == FindKind.Gone);

        Assert.Null(gone.Href);
        Assert.DoesNotContain("{", gone.OldNameOfAnyMix);
        Assert.StartsWith("Gone. ", gone.What);
        Assert.Contains(why, gone.What);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("!?")]
    [Trait("Verifies", "ADMIN-020")]
    public void WithNothingToLookForNothingIsLookedFor(string typed) => Assert.Null(_all.Find(typed));

    [Fact]
    [Trait("Verifies", "ADMIN-020")]
    public void WhatNothingHasIsAnEmptyAnswer() => Assert.Empty(_all.Find("zebra")!.All);
}
