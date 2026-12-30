using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Application.Commands;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.YourData;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class AccountDeletingTests : AccountTestBase
{
    private const string Armed = "No, I want to permanently delete data";

    private readonly Dictionary<MixEnum, int> _kept = new() { [MixEnum.XX] = 412, [MixEnum.Phoenix] = 1876, [MixEnum.Phoenix2] = 2314, [MixEnum.Prime2] = 6 };
    private readonly Dictionary<MixEnum, int> _broken = new() { [MixEnum.Phoenix] = 3, [MixEnum.Phoenix2] = 12 };

    public AccountDeletingTests()
    {
        Answer<GetMixesWithScoresQuery, IReadOnlyList<MixScoreCount>>(_ => new[] { MixEnum.Prex, MixEnum.Prime2, MixEnum.XX, MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise }
            .Select(mix => new MixScoreCount(mix, _kept.GetValueOrDefault(mix), mix is MixEnum.XX or MixEnum.Phoenix or MixEnum.Phoenix2 or MixEnum.Rise)).ToArray());
        Answer<GetBrokenRecordCountsQuery, IReadOnlyList<BrokenRecordCount>>(_ => new[] { MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade }
            .Select(mix => new BrokenRecordCount(mix, _broken.GetValueOrDefault(mix))).ToArray());
        Answer<GetTitleProgressQuery, IEnumerable<TitleProgress>>(_ =>
            PhoenixTitleList.BuildProgress(new Dictionary<Guid, Chart>(), Array.Empty<RecordedPhoenixScore>(), new HashSet<Name> { "Expert Lv. 1", "Expert Lv. 2", "Advanced Lv. 10" }));
        Answer<GetPlayerFolderLevelsQuery, IEnumerable<FolderLevelRecord>>(query => Enumerable.Range(10, query.Mix == MixEnum.Phoenix2 ? 2 : 1)
            .Select(level => new FolderLevelRecord(query.Mix, ChartType.Single, level, 8, 8, 990_000)).Append(new FolderLevelRecord(query.Mix, ChartType.Single, 20, 8, 7, 990_000)));
        Answer<DeleteBrokenRecordsCommand, int>(command =>
        {
            var removed = command.Mixes.Sum(mix => _broken.GetValueOrDefault(mix));
            foreach (var mix in command.Mixes.Where(_broken.ContainsKey))
            {
                _kept[mix] -= _broken[mix];
                _broken.Remove(mix);
            }

            return removed;
        });
        Mediator.Setup(m => m.Send(It.IsAny<WipeUserScoresCommand>(), It.IsAny<CancellationToken>())).Callback((WipeUserScoresCommand command, CancellationToken _) =>
        {
            if (!command.Items.HasFlag(ScoreDeletionItems.BestScores)) return;
            foreach (var mix in command.Mixes)
            {
                _kept.Remove(mix);
                _broken.Remove(mix);
            }
        }).Returns(Task.CompletedTask);
    }

    private object[] Sent => Mediator.Invocations.Select(call => call.Arguments[0]).Where(sent => sent is WipeUserScoresCommand or DeleteMyContributionsCommand or DeleteBrokenRecordsCommand).ToArray();

    private static string Flat(IElement element) => string.Join(" ", element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string Heading(IRenderedFragment page) => page.Find(".ac-pane figcaption b").TextContent;

    private static string Corner(IRenderedFragment page) => page.Find(".ac-pane figcaption [role=status]").TextContent.Trim();

    private static string Line(IRenderedFragment page) => Flat(page.Find(".ac-final small"));

    private static string[] Left(IRenderedFragment page) => page.FindAll(".ac-left > li").Select(row =>
        $"{row.QuerySelector("img")?.GetAttribute("alt") ?? Flat(row.QuerySelector(".piu-art")!)} {row.QuerySelector("b")!.TextContent}: {string.Join(", ", row.QuerySelectorAll("p > *").Select(word => word.LocalName == "s" ? $"-{word.TextContent}-" : word.TextContent))}").ToArray();

    private static IElement Delete(IRenderedFragment page) => page.Find(".ac-final [data-for-good]");

    private static IElement Box(IRenderedFragment page, string words) => page.FindAll(".ac-pane .piu-check").Single(box => Flat(box) == words).QuerySelector("input")!;

    private static IElement Chip(IRenderedFragment page, MixEnum mix) => page.FindAll(".ac-form .piu-chip").Single(chip => chip.ChildNodes.OfType<IText>().Any(text => text.Data.Trim() == mix.GetName())).QuerySelector("input")!;

    private static Task Press(IRenderedFragment page, string words) => page.FindAll(".ac-pane .piu-btn").First(button => Flat(button) == words).ClickAsync(new MouseEventArgs());

    private static async Task Tick(IRenderedFragment page, params string[] boxes)
    {
        foreach (var words in boxes) await Box(page, words).ChangeAsync(new() { Value = !Box(page, words).HasAttribute("data-on") });
    }

    private static async Task Pick(IRenderedFragment page, params MixEnum[] mixes)
    {
        foreach (var mix in mixes) await Chip(page, mix).ChangeAsync(new() { Value = !Chip(page, mix).HasAttribute("data-on") });
    }

    private async Task<IRenderedFragment> OpenArmed()
    {
        var page = Open("/Account?open=delete");
        await Tick(page, Armed);
        Assert.Single(page.FindAll(".ac-arm input[checked]"));
        return page;
    }

    [Fact]
    [Trait("Verifies", "DELDATA-001")]
    [Trait("Verifies", "DELDATA-002")]
    [Trait("Verifies", "ACCOUNT-025")]
    public async Task DeletingStandsBehindYourDataAndUndoingComesFirst()
    {
        var page = Open("/Account?open=data");
        await Press(page, "Manage or delete my data");

        Assert.Equal("Delete scores and other data", page.Find("dialog .head h2").TextContent);
        Assert.Equal("What you pick goes at once and for good. Undoing an import is the gentler way, and it’s the first thing here.", page.Find(".ac-lede").TextContent);
        Assert.Equal("data", Assert.Single(page.FindAll(".ac-list [data-open]")).GetAttribute("data-row"));
        Assert.Contains("Address = /Account?open=delete, Row = data", Script.Invocations["show"][^1].Arguments[0]!.ToString());
        Assert.Equal(new[] { "Had a bad import?", "Broken personal bests", "Delete your account" }, page.FindAll(".ac-line b").Select(line => line.TextContent));

        await Press(page, "Undo an import instead");
        Assert.Equal("Undo an import", page.Find("dialog .head h2").TextContent);
        await Press(page, "Go to Delete");
        Assert.Equal("Delete scores and other data", page.Find("dialog .head h2").TextContent);
        await Press(page, "Cancel");
        Assert.Equal("Scores kept, by mix", Heading(page));
        Assert.Empty(Sent);
    }

    [Fact]
    [Trait("Verifies", "DELDATA-001")]
    public void TheAddressOfTodayOpensTheNewOneAndSendsAVisitorToSignIn()
    {
        Assert.Equal("Delete scores and other data", RenderComponent<DataDelete>().Find("dialog .head h2").TextContent);

        AVisitor();
        RenderComponent<DataDelete>();

        Assert.EndsWith("/Login", Nav.Uri);
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public void WhereItIsNotOnTheAddressIsTodaysPageForPlayerAndVisitor(FeatureState state)
    {
        Toggles.Set(FeatureToggle.AccountPage, state);

        var page = RenderComponent<DataDelete>();

        Assert.Empty(page.FindAll(".ac-page"));
        Assert.Contains("No — I want to permanently delete data.", page.Markup);
        AVisitor();
        Assert.Throws<InvalidOperationException>(() => RenderComponent<DataDelete>());
        Assert.DoesNotContain("/Login", Nav.Uri);
    }

    private void AVisitor()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        CurrentUser.SetupGet(c => c.User).Throws(new InvalidOperationException());
    }

    [Fact]
    [Trait("Verifies", "DELDATA-007")]
    [Trait("Verifies", "DELDATA-017")]
    public async Task TheWindowShowsWhatEachMixHoldsAndCrossesOutWhatThePickTakes()
    {
        var page = await OpenArmed();
        Assert.Equal(("What’s kept about you", "Only you see this"), (Heading(page), Corner(page)));
        Assert.Equal(new[]
        {
            "Phoenix 2 2,314: PUMBILITY 17,738, DIAMOND LV.4, 2 folder lamps, 12 broken", "Phoenix 1,876: PUMBILITY 18,326, Expert Lv. 2, 1 folder lamp, 3 broken", "XX 412: ", "Prime 2 6: "
        }, Left(page));
        Assert.Equal(new[] { "--share:1;--broken:0.02", "--share:0.8107;--broken:0.02", "--share:0.178;--broken:0.02", "--share:0.0026;--broken:0.02" }, page.FindAll(".ac-left .bar").Select(bar => bar.GetAttribute("style")));
        Assert.Equal(new[] { 2, 2, 1, 1 }, page.FindAll(".ac-left .bar").Select(bar => bar.ChildElementCount));

        await Pick(page, MixEnum.Phoenix2);
        await Tick(page, "Play history", "Milestones");

        Assert.Equal("What would be left", Heading(page));
        Assert.Equal("Phoenix 2 0: -PUMBILITY 17,738-, -DIAMOND LV.4-, -2 folder lamps-, -12 broken-, -Play history-, -Milestones-", Left(page)[0]);
        Assert.Equal("Phoenix 1,876: PUMBILITY 18,326, Expert Lv. 2, 1 folder lamp, 3 broken", Left(page)[1]);
        Assert.Equal(new[] { true, false, false, false }, page.FindAll(".ac-left > li").Select(row => row.HasAttribute("data-out")));

        await Tick(page, "Best scores", "Co-op ratings");
        Assert.Equal("Phoenix 2 2,314: PUMBILITY 17,738, DIAMOND LV.4, 2 folder lamps, 12 broken, -Play history-, -Milestones-", Left(page)[0]);
        Assert.Equal(new[] { "On every mix", "Co-op ratings" }, page.FindAll(".ac-given > *").Select(Flat));
        Assert.Empty(Sent);
    }

    [Fact]
    [Trait("Verifies", "DELDATA-017")]
    public void ASingleBrokenRecordIsSaidAsOneInTheWindowToo()
    {
        _broken[MixEnum.Phoenix] = 1;

        Assert.EndsWith(", 1 broken", Left(Open("/Account?open=delete"))[1]);
        Assert.Contains("1 broken", TextsAskedFor);
    }

    [Fact]
    [Trait("Verifies", "DELDATA-017")]
    [Trait("Verifies", "BEST-012")]
    public void APlayerWithNoRecordsReadsThatNoneAreKeptAndNoFigureIsAskedFor()
    {
        _kept.Clear();
        _broken.Clear();

        var page = Open("/Account?open=delete");

        Assert.Equal("No scores are kept.", Flat(page.Find(".ac-pane .ac-none")));
        Assert.Contains("None of your records are failed runs. Nothing to clean up here.", page.Find(".ac-pane").TextContent);
        Assert.True(page.FindAll(".ac-line .piu-btn").Single(button => Flat(button) == "Remove broken records").HasAttribute("disabled"));
        Assert.DoesNotContain(Mediator.Invocations, call => call.Arguments[0] is GetPlayerStatsQuery or GetTitleProgressQuery or GetPlayerFolderLevelsQuery);
    }

    [Theory]
    [Trait("Verifies", "DELDATA-007")]
    [Trait("Verifies", "DELDATA-017")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AMixWithoutRecordsStandsInTheWindowOnceSomethingElseOfItIsPicked(bool hasOthers)
    {
        if (!hasOthers) _kept.Clear();
        var page = await OpenArmed();
        var atFirst = Left(page);
        await Pick(page, MixEnum.Rise);
        Assert.Equal(atFirst, Left(page));

        await Tick(page, "Best scores", "Play history", "Milestones");

        Assert.Equal(atFirst.Append("Rise 0: -Play history-, -Milestones-"), Left(page));
        Assert.Equal((false, "--share:0"), (page.FindAll(".ac-left > li")[^1].HasAttribute("data-out"), page.FindAll(".ac-left .bar")[^1].GetAttribute("style")));
        Assert.Empty(page.FindAll(".ac-pane .ac-none"));
        await Delete(page).ClickAsync(new MouseEventArgs());
        Assert.Equal(new[] { MixEnum.Rise }, Assert.IsType<WipeUserScoresCommand>(Assert.Single(Sent)).Mixes);
        Assert.Equal(atFirst, Left(page));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-022")]
    public void FiguresAreAskedForMixesWithRecordsAndPumbilityOnlyAndTitlesWhereNoLevelSaysThem()
    {
        _kept.Remove(MixEnum.Phoenix);
        _kept[MixEnum.Rise] = 4;
        Open("/Account?open=delete");

        Assert.Equal(new[] { MixEnum.Phoenix2, MixEnum.Rise }, Asked<GetPlayerStatsQuery>().Select(query => query.Mix));
        Assert.Equal(new[] { MixEnum.Phoenix2, MixEnum.Rise }, Asked<GetPlayerFolderLevelsQuery>().Select(query => query.Mix));
        Assert.Empty(Asked<GetTitleProgressQuery>());

        T[] Asked<T>() => Mediator.Invocations.Select(call => call.Arguments[0]).OfType<T>().ToArray();
    }

    [Fact]
    [Trait("Verifies", "DELDATA-003")]
    public async Task NothingAnswersAndNothingGoesOutUntilTheBoxIsTicked()
    {
        var page = Open("/Account?open=delete");
        Assert.True(page.Find(".ac-form").HasAttribute("inert"));
        await Pick(page, MixEnum.Phoenix2);
        await Tick(page, "Co-op ratings");
        await Press(page, "All mixes");
        await Delete(page).ClickAsync(new MouseEventArgs());
        Assert.Equal(("What’s kept about you", "Select what to delete"), (Heading(page), Flat(Delete(page))));
        Assert.Empty(Sent);

        await Tick(page, Armed);
        Assert.False(page.Find(".ac-form").HasAttribute("inert"));
        await Pick(page, MixEnum.Phoenix2);
        Assert.True(Chip(page, MixEnum.Phoenix2).HasAttribute("data-on"));
        Assert.False(Delete(page).HasAttribute("disabled"));

        await Tick(page, Armed);
        Assert.True(page.Find(".ac-form").HasAttribute("inert"));
        Assert.True(Delete(page).HasAttribute("disabled"));
        await Delete(page).ClickAsync(new MouseEventArgs());
        var button = page.FindComponents<ScoreTracker.Components.Button>().Single(each => Flat(each.Find(".piu-btn")) == "Delete my Phoenix 2 scores").Instance;
        await page.InvokeAsync(() => button.OnClick.InvokeAsync());

        Assert.Empty(Sent);
    }

    [Fact]
    [Trait("Verifies", "DELDATA-004")]
    public async Task TheMixesOfferedAreTheMainOnesAndThoseWithRecordsAndMoreShowsTheRest()
    {
        var page = await OpenArmed();
        Assert.Equal(new[] { "Prime 26", "XX412", "Phoenix1,876", "Phoenix 22,314", "Rise" }, Chips());
        Assert.DoesNotContain("Clear", Buttons());

        await Press(page, "More Mixes");
        Assert.Equal(6, Chips().Length);
        Assert.Equal(MixEnum.Prex.GetName(), Chips()[0]);
        Assert.DoesNotContain("More Mixes", Buttons());

        await Pick(page, MixEnum.Phoenix, MixEnum.Prex);
        await Press(page, "Clear");
        Assert.Empty(page.FindAll(".piu-chip [data-on]"));

        string[] Chips() => page.FindAll(".ac-form .piu-chip").Select(Flat).ToArray();
        string[] Buttons() => page.FindAll(".ac-form .piu-btn").Select(Flat).ToArray();
    }

    [Fact]
    [Trait("Verifies", "DELDATA-005")]
    [Trait("Verifies", "DELDATA-006")]
    public async Task TheScoresItemsNeedAMixAndTheContributionsDoNot()
    {
        var page = await OpenArmed();
        Assert.Equal(new[] { "Best scores", "Play history", "Rating history", "Session roundups & highlights", "Milestones" }, page.FindAll(".ac-form > section .piu-check").Select(Flat));
        Assert.Equal(new[] { "Chart difficulty ratings", "Chart preference ratings", "Co-op ratings", "Weekly & Daily Step entries", "Tournament results", "Community memberships" }, page.FindAll(".ac-form details .piu-check").Select(Flat));
        Assert.Equal(new[] { "Best scores" }, Ticked());
        Assert.False(page.Find(".ac-form details").HasAttribute("open"));
        Assert.Contains("pick a mix first", page.Find(".ac-form").TextContent);
        Assert.True(Box(page, "Play history").HasAttribute("disabled"));
        Assert.False(Box(page, "Tournament results").HasAttribute("disabled"));

        await Pick(page, MixEnum.Phoenix);
        await Tick(page, "Play history");
        Assert.Contains("selected mixes only", page.Find(".ac-form").TextContent);
        Assert.Equal(new[] { "Best scores", "Play history" }, Ticked());
        await Pick(page, MixEnum.Phoenix);

        Assert.Contains("pick a mix first", page.Find(".ac-form").TextContent);
        Assert.Empty(Ticked());

        string[] Ticked() => page.FindAll(".ac-form .piu-check").Where(box => box.QuerySelector("[data-on]") != null).Select(Flat).ToArray();
    }

    public static TheoryData<string, MixEnum[], string[], string, string, string[]> EveryWay => new()
    {
        {
            "one mix", [MixEnum.Phoenix2], [], "Delete my Phoenix 2 scores", "Your PUMBILITY, your titles and your folder progress are reset on Phoenix 2. Other mixes are untouched.",
            [Wipe(ScoreDeletionItems.BestScores, MixEnum.Phoenix2)]
        },
        {
            "two mixes and more than their scores", [MixEnum.Phoenix2, MixEnum.XX], ["Play history", "Rating history"], "Delete my XX, Phoenix 2 scores",
            "Your PUMBILITY, your titles and your folder progress are reset on XX and Phoenix 2. Other mixes are untouched.",
            [Wipe(ScoreDeletionItems.BestScores | ScoreDeletionItems.PlayHistory | ScoreDeletionItems.RatingHistory, MixEnum.XX, MixEnum.Phoenix2)]
        },
        {
            "three mixes", [MixEnum.Phoenix2, MixEnum.XX, MixEnum.Phoenix], [], "Delete my XX, Phoenix, Phoenix 2 scores",
            "Your PUMBILITY, your titles and your folder progress are reset on XX, Phoenix and Phoenix 2. Other mixes are untouched.",
            [Wipe(ScoreDeletionItems.BestScores, MixEnum.XX, MixEnum.Phoenix, MixEnum.Phoenix2)]
        },
        {
            "every mix", [], ["All mixes"], "Delete all my scores", "Your PUMBILITY, your titles and your folder progress are reset everywhere.",
            [Wipe(ScoreDeletionItems.BestScores, MixEnum.Prex, MixEnum.Prime2, MixEnum.XX, MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise)]
        },
        {
            "a mix without its best scores", [MixEnum.Phoenix], ["Best scores", "Session roundups & highlights", "Milestones"], "Delete the data I selected", "What you picked goes, and nothing else does.",
            [Wipe(ScoreDeletionItems.Highlights | ScoreDeletionItems.Milestones, MixEnum.Phoenix)]
        },
        {
            "contributions alone", [], ["Chart difficulty ratings", "Tournament results"], "Delete the data I selected", "What you picked goes, and nothing else does.",
            [Take(ContributionDeletionItems.ChartDifficultyRatings | ContributionDeletionItems.TournamentResults)]
        },
        {
            "every contribution", [], ["Chart difficulty ratings", "Chart preference ratings", "Co-op ratings", "Weekly & Daily Step entries", "Tournament results", "Community memberships"], "Delete the data I selected",
            "What you picked goes, and nothing else does.", [Take(ContributionDeletionItems.Everything)]
        },
        {
            "scores and a contribution", [MixEnum.XX], ["Community memberships"], "Delete my XX scores", "Your PUMBILITY, your titles and your folder progress are reset on XX. Other mixes are untouched.",
            [Wipe(ScoreDeletionItems.BestScores, MixEnum.XX), Take(ContributionDeletionItems.CommunityMemberships)]
        },
        { "a mix with nothing ticked", [MixEnum.XX], ["Best scores"], "Select what to delete", "Pick what should go, and it’s crossed out above before you press.", [] }
    };

    private static string Wipe(ScoreDeletionItems items, params MixEnum[] mixes) => Told(new WipeUserScoresCommand(MyId, mixes, items));

    private static string Take(ContributionDeletionItems items) => Told(new DeleteMyContributionsCommand(MyId, items));

    private static string Told(object sent) => sent is WipeUserScoresCommand wipe ? $"{wipe.UserId}: {wipe.Items} of {string.Join(", ", wipe.Mixes)}" : sent.ToString()!;

    [Theory]
    [MemberData(nameof(EveryWay))]
    [Trait("Verifies", "DELDATA-007")]
    [Trait("Verifies", "DELDATA-008")]
    [Trait("Verifies", "DELDATA-009")]
    public async Task WhatTheButtonNamesGoesOutOnceAndNothingElse(string way, MixEnum[] mixes, string[] presses, string button, string line, string[] goesOut)
    {
        var page = await OpenArmed();
        await Pick(page, mixes);
        foreach (var words in presses) await (words == "All mixes" ? Press(page, words) : Tick(page, words));
        Assert.Equal((button, line), (Flat(Delete(page)), Line(page)));
        Assert.Equal(goesOut.Length == 0, Delete(page).HasAttribute("disabled"));
        Assert.True(Sent.Length == 0, way);

        await Delete(page).ClickAsync(new MouseEventArgs());

        Assert.Equal(goesOut, Sent.Select(Told));
        if (goesOut.Length == 0) return;
        Assert.Equal("Your data has been deleted", Corner(page));
        Assert.Equal(("What’s kept about you", "Select what to delete"), (Heading(page), Flat(Delete(page))));
        Assert.False(Box(page, Armed).HasAttribute("data-on"));
        Assert.True(page.Find(".ac-form").HasAttribute("inert"));
        Assert.Empty(page.FindAll(".ac-form [data-on], .ac-left s, .ac-given"));
        Assert.Equal(_kept.Count, page.FindAll(".ac-left > li").Count);
    }

    [Fact]
    [Trait("Verifies", "DELDATA-008")]
    public async Task APressOnAButtonThatSaidSomethingElseNeverDeletesTheNewPick()
    {
        var page = await OpenArmed();
        await Pick(page, MixEnum.Phoenix2);
        var whatItSaid = page.FindComponents<ScoreTracker.Components.Button>().Single(each => Flat(each.Find(".piu-btn")) == "Delete my Phoenix 2 scores").Instance;

        await Pick(page, MixEnum.Phoenix);
        await Tick(page, "Community memberships");
        Assert.Equal("Delete my Phoenix, Phoenix 2 scores", Flat(Delete(page)));
        await page.InvokeAsync(() => whatItSaid.OnClick.InvokeAsync());

        Assert.Equal(new[] { Wipe(ScoreDeletionItems.BestScores, MixEnum.Phoenix2) }, Sent.Select(Told));
    }

    [Fact]
    [Trait("Verifies", "DELDATA-008")]
    [Trait("Verifies", "DELDATA-009")]
    public async Task WhileADeleteRunsNothingElseStartsAndASecondPressFindsNothingToDo()
    {
        var running = new TaskCompletionSource();
        Mediator.Setup(m => m.Send(It.IsAny<WipeUserScoresCommand>(), It.IsAny<CancellationToken>())).Returns(running.Task);
        var page = await OpenArmed();
        await Pick(page, MixEnum.Phoenix2);
        var press = page.FindComponents<ScoreTracker.Components.Button>().Single(each => Flat(each.Find(".piu-btn")) == "Delete my Phoenix 2 scores").Instance.OnClick;

        var delete = Delete(page).ClickAsync(new MouseEventArgs());

        Assert.Equal("true", Delete(page).GetAttribute("aria-busy"));
        Assert.True(page.Find(".ac-form").HasAttribute("inert"));
        Assert.True(Box(page, Armed).HasAttribute("disabled"));
        var more = new[] { page.InvokeAsync(() => press.InvokeAsync()), Pick(page, MixEnum.Phoenix), Press(page, "Remove 15 broken records"), Press(page, "Phoenix 2 only") };
        Assert.Equal("Delete my Phoenix 2 scores", Flat(Delete(page)));
        Assert.Single(Sent);

        await page.InvokeAsync(running.SetResult);
        await Task.WhenAll(more.Append(delete));
        Assert.Equal("Your data has been deleted", Corner(page));
        await page.InvokeAsync(() => press.InvokeAsync());
        Assert.Single(Sent);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task ADeleteThatBreaksIsSaidAndThePickStays()
    {
        Mediator.Setup(m => m.Send(It.IsAny<DeleteMyContributionsCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var page = await OpenArmed();
        await Pick(page, MixEnum.Phoenix2);
        await Tick(page, "Co-op ratings");

        await Delete(page).ClickAsync(new MouseEventArgs());

        Assert.Contains(JSInterop.Invocations, call => call.Identifier == "PIU.toast" && $"{call.Arguments[1]}".Contains("That didn’t work."));
        Assert.Equal("Only you see this", Corner(page));
        Assert.Equal(("Delete my Phoenix 2 scores", null), (Flat(Delete(page)), Delete(page).GetAttribute("aria-busy")));
        Assert.DoesNotContain(Left(page), row => row.StartsWith("Phoenix 2 ", StringComparison.Ordinal));
    }

    [Theory]
    [Trait("Verifies", "BEST-012")]
    [Trait("Verifies", "DELDATA-004")]
    [InlineData("Remove 15 broken records", "Removed 15 broken records", new[] { MixEnum.Phoenix, MixEnum.Phoenix2 })]
    [InlineData("Phoenix 2 only", "Removed 12 broken records", new[] { MixEnum.Phoenix2 })]
    public async Task BrokenRecordsGoWithoutTheBoxFromAllMixesOrFromOne(string button, string said, MixEnum[] mixes)
    {
        var page = Open("/Account?open=delete");
        Assert.Contains("On 15 charts your record is a run that failed the stage, because “Record broken scores as your best” was on when you imported. Your play history keeps them. With that turned back on, another import brings them back.", Flat(page.Find(".ac-pane")));

        await Press(page, button);

        var sent = Assert.IsType<DeleteBrokenRecordsCommand>(Assert.Single(Sent));
        Assert.Equal((MyId, string.Join(",", mixes)), (sent.UserId, string.Join(",", sent.Mixes)));
        Assert.Equal(said, Corner(page));
        Assert.Equal("Phoenix 2 2,302: PUMBILITY 17,738, DIAMOND LV.4, 2 folder lamps", Left(page)[0]);
        Assert.Contains("Phoenix 22,302", page.FindAll(".ac-form .piu-chip").Select(Flat));
        Assert.Equal(["Undo an import instead", mixes.Length == 1 ? "Remove 3 broken records" : "Remove broken records"], page.FindAll(".ac-line:not(.ac-danger) .piu-btn").Select(Flat));
    }

    [Fact]
    [Trait("Verifies", "BEST-012")]
    public async Task ASingleBrokenRecordIsSaidAsOne()
    {
        _broken.Clear();
        _broken[MixEnum.Phoenix2] = 1;
        var page = Open("/Account?open=delete");
        Assert.Contains("On 1 chart your record is a run", page.Find(".ac-pane").TextContent);

        await Press(page, "Remove 1 broken record");

        Assert.Equal("Removed 1 broken record", Corner(page));
    }

    [Theory]
    [Trait("Verifies", "DELDATA-010")]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyTheMaintainerIsNotOfferedToDeleteTheirAccount(bool isMaintainer)
    {
        if (isMaintainer) Me = TheMaintainer;

        var page = Open("/Account?open=delete");

        Assert.Equal(!isMaintainer, page.FindAll(".ac-pane .piu-btn").Any(button => Flat(button) == "Delete my account"));
        Assert.Equal(!isMaintainer, page.Find(".ac-pane").TextContent.Contains("Everything goes: scores, history, votes, tournament results, communities, and the account itself."));
    }

    [Fact]
    [Trait("Verifies", "DELDATA-017")]
    public void TheWindowStaysInViewOnlyWhenItLeavesRoomForTheForm()
    {
        foreach (var mix in new[] { MixEnum.Prex, MixEnum.Rise }) _kept[mix] = 1;
        Assert.True(Open("/Account?open=delete").Find(".ac-pane .ac-window").HasAttribute("data-follows"));

        Answer<GetMixesWithScoresQuery, IReadOnlyList<MixScoreCount>>(_ => Enum.GetValues<MixEnum>().Take(7).Select(mix => new MixScoreCount(mix, 5, false)).ToArray());
        Assert.False(Open("/Account?open=delete").Find(".ac-pane .ac-window").HasAttribute("data-follows"));
    }
}
