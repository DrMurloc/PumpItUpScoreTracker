using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Randomizer;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class TournamentSetupTests : TournamentTestBase
{
    private const string Window = "rz-rounds";
    private const string Refused = "User is not authorized to manage this tournament's randomizer settings.";

    private static readonly string[] TheRounds = ["Pools", "Top 32", "Top 16", "Top 8", "Quarterfinals", "Semifinals", "Finals"];

    [Fact]
    [Trait("Verifies", "TDRAW-030")]
    [Trait("Verifies", "TDRAW-006")]
    public void TheEveningBeforeThePresetsAreThePageAndTheirOwnNamesComeFirst()
    {
        Holds(TournamentRole.HeadTournamentOrganizer);
        Own("Warm-up", "level = S20", 5);
        Own("one of each", "level = S21", 3);
        Own("Another mix", "level = S20", 5, MixEnum.Phoenix);
        Own("finals", "level = S22", 1);

        var page = Open();

        Assert.Equal(("Presets", "What each round draws"), (page.Find(".rz-first h2").TextContent, page.Find(".rz-first .note").TextContent));
        Assert.Equal(["finals", "one of each", "Warm-up", ..TheRounds.SkipLast(1)], NamesIn(page));
        page.HasWhatItsScriptLooksFor(".rz-names > button", "#rz-new input", "#rz-new .piu-listrow button");
        Assert.Empty(page.FindAll(".rz-none, #rz-rounds, [commandfor=rz-rounds]"));
        Assert.Equal(["secondary", "secondary"], page.FindAll("[command=show-modal][commandfor=rz-new]").Select(button => button.GetAttribute("data-kind") ?? "secondary"));
    }

    [Theory]
    [InlineData(TournamentRole.HeadTournamentOrganizer, false, true, true)]
    [InlineData(TournamentRole.TournamentOrganizer, false, true, false)]
    [InlineData(TournamentRole.Assistant, false, false, false)]
    [InlineData(null, true, true, true)]
    [InlineData(null, false, false, false)]
    [Trait("Verifies", "TDRAW-002")]
    [Trait("Verifies", "TDRAW-030")]
    [Trait("Verifies", "TOURN-012")]
    public async Task EachRoleFindsThePresetsAndManageTournamentWhereTheyAreTheirs(TournamentRole? role, bool isTheMaintainer, bool sets, bool manages)
    {
        Holds(role);
        CurrentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(isTheMaintainer);
        Rounds.AddRange([ARound("Pools", "level = S20", 5), AWaiting("Finals")]);
        var page = Open();
        Assert.Equal((sets ? 1 : 0, sets ? 0 : 1), (page.FindAll(".rz-first").Count, page.FindAll(".rz-none").Count));
        Assert.Equal((manages, manages ? 1 : 0), (MenuOf(page).Contains("Manage tournament"), page.FindAll("#rz-manage").Count));

        await ElsewhereAsync(AMatch("Pools #1"), now => now);

        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".rz-first, .rz-none")));
        Assert.Equal(sets ? 1 : 0, page.FindAll("#rz-rounds").Count);
        Assert.Equal(sets ? 2 : 0, page.FindAll("[command=show-modal][commandfor=rz-rounds]").Count);
        Assert.Equal(manages ? ["Presets", "Manage tournament"] : sets ? ["Presets"] : [], MenuOf(page));
        Assert.Equal(sets && !manages, page.FindAll(".rz-menu[data-narrow]").Count == 1);
        Assert.Equal(sets ? 0 : 1, page.FindAll(".piu-fold summary").Count(fold => fold.TextContent == "What each round draws"));
        if (!sets) Assert.Equal(["Pools"], page.FindAll(".piu-fold .piu-listrow .title").Select(row => row.TextContent));

        foreach (var (at, name) in new[] { ("?preset=Pools", "Pools"), ("?preset=finals", "Finals") })
        {
            var preset = Open(at);
            Assert.Equal(sets ? 1 : 0, preset.FindAll(".rz[data-made]").Count);
            Assert.Equal($"/Tournament/{Tournament}{(sets ? $"?preset={name}" : "")}", OpenedAt(preset));
        }

        Assert.Equal($"/Tournament/{Tournament}", OpenedAt(Open("?preset=Nobody%20has%20it")));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    public async Task APressBringsAPresetOfTheirOwnWithItsDrawAndARoundAsANameThatWaits()
    {
        Holds(TournamentRole.TournamentOrganizer);
        Own("Warm-up", "level = S20", 5);
        var page = Open();

        foreach (var name in new[] { "Finals", "Warm-up", "Quarterfinals", "Pools" }) await PressAsync(page, ".rz-names button", button => button.TextContent == name);

        Assert.Equal(["Pools: Set the draw", "Quarterfinals: Set the draw", "Finals: Set the draw", "Warm-up: 5 S20"], RowsIn(page));
        Assert.Equal(["primary", "", ""], page.FindAll(".rz-their .acts > .piu-btn").Select(button => button.GetAttribute("data-kind")!.Replace("secondary", "")));
        Assert.Equal(["Top 32", "Top 16", "Top 8", "Semifinals"], NamesIn(page));
        Assert.Equal(new AddTournamentPresetCommand(Tournament, "Warm-up", MixEnum.Phoenix2, Presets[0].Plan), Sent[1]);

        await TypeAsync(page, " warm-UP ");
        Assert.Equal((4, "Warm-up"), (Sent.Count, JSInterop.Invocations["shows"].Single().Arguments[0]));
        page.HasWhatItsScriptLooksFor("[data-preset='Warm-up']");
        await TypeAsync(page, "Losers’ round");
        Assert.Equal("Losers’ round: Set the draw", RowsIn(page)[^1]);
        await PressAsync(page, ".rz-pair .piu-btn");
        Assert.Empty(page.FindAll(".rz-pair .error"));
        Clock.Goes(1);
        await PressAsync(page, ".rz-pair .piu-btn");
        Assert.Equal("Give it a name.", page.Find(".rz-pair .error").TextContent.Trim());
        await TypeAsync(page, new string('n', 101));
        Assert.Equal(5, Sent.Count);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    public async Task ADeleteAsksOnlyWhereThereIsADrawToLose()
    {
        Holds(TournamentRole.TournamentOrganizer);
        Rounds.AddRange([ARound("Pools", "level = S20", 5), AWaiting("Finals")]);
        AMatch("Pools #1");
        var page = Open();
        await TurnAsync(page, Window, true);

        Assert.Equal("Delete Pools?", page.Find("#rz-rounds .piu-confirm .words b").TextContent);
        await PressAsync(page, "#rz-rounds .acts > .piu-iconbtn");
        Assert.Equal(new DeleteTournamentRandomSettingsCommand(Tournament, "Finals"), Sent.Single());
        await PressAsync(page, "#rz-rounds [data-yes]");

        Assert.Empty(Rounds);
        Assert.Empty(page.FindAll("#rz-rounds .piu-listrow"));
        Assert.Equal(TheRounds, NamesIn(page));
        Assert.Equal(5, CardsIn(page, "Pools #1").Length);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    [Trait("Verifies", "PRESET-003")]
    [Trait("Verifies", "TDRAW-031")]
    public async Task PresetsFromBeforeThereWerePlansReadRightEverywhereAndOpen()
    {
        Holds(TournamentRole.HeadTournamentOrganizer);
        On(MixEnum.Phoenix2, new() { });
        foreach (var level in Enumerable.Range(15, 12))
        foreach (var i in Enumerable.Range(1, 12))
            Charts.With($"Song {level} {i} S{level}", $"Tune {level} {i} D{level}");
        Rounds.AddRange([
            FromBefore("Warmup", 5, 1, [16, 17, 18, 19, 20], [], settings => { foreach (var level in Enumerable.Range(16, 5)) settings.LevelMinimums[level] = 1; }),
            FromBefore("Test", 1, 0, [15], []),
            FromBefore("Full tournament test", 30, 0, [20, 21, 22, 23, 24, 25, 26], [22, 23, 24, 25, 26], settings =>
            {
                foreach (var (level, cards) in new[] { (20, 4), (21, 4), (22, 5), (23, 8), (24, 10), (25, 8), (26, 4) }) settings.LevelMinimums[level] = cards;
            })
        ]);
        string[] says = ["Warmup: 5 S16–S20 1 each, Arcade only", "Test: 1 S15 Arcade only", "Full tournament test: 4 S20 Only Arcade or remixes, 4 S21 Only Arcade or remixes, 5 S22 and D22 Only Arcade or remixes, 8 S23 and D23 Only Arcade or remixes, 10 S24 and D24 Only Arcade or remixes, 8 S25 and D25 Only Arcade or remixes, 4 S26 and D26 Only Arcade or remixes"];

        var page = Open();
        Assert.Equal(says, RowsIn(page));
        await TurnAsync(page, NewMatch.Name, true);
        Assert.Equal(says, RowsIn(page, "#rz-new").SkipLast(1));
        AMatch("R1");
        Holds(null);
        Assert.Equal(says, RowsIn(Open(), ".piu-fold"));

        Holds(TournamentRole.TournamentOrganizer);
        var warmup = Open("?preset=Warmup");
        Assert.Equal(["S16", "S17", "S18", "S19", "S20"], CardsOn(warmup).Select(card => card.Split(' ')[^1]));
        Assert.Equal("Easiest first", warmup.Find("#rz-rules .piu-seg label:has([data-on])").TextContent.Trim());
        Assert.Equal(["S15"], CardsOn(Open("?preset=test")).Select(card => card.Split(' ')[^1]));
        var full = Open("?preset=Full%20tournament%20test");
        Assert.Equal((43, 7), (CardsOn(full).Length, RowsOn(full).Length));
        Assert.Empty(Sent);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-031")]
    public async Task APresetsDrawIsOnlyATryUntilSaveWritesItsPlan()
    {
        Holds(TournamentRole.HeadTournamentOrganizer);
        Rounds.Add(ARound("Quarterfinals", "level = S20", 5, MixEnum.Phoenix));
        AMatch("Pools #1");
        var page = Open();
        await TurnAsync(page, Window, true);
        Assert.Equal(["Quarterfinals: 5 S20 Phoenix"], RowsIn(page, "#rz-rounds"));

        await PressAsync(page, "#rz-rounds button.title");
        Assert.Equal(("Quarterfinals", "The cards here are only a try.", "Quarterfinals · Bumble Bee Brawl"), (page.Find(".rz-head h1").TextContent, page.Find(".rz-head .piu-lede").TextContent, TitleOf(page)));
        Assert.Equal((5, MixEnum.Phoenix), (CardsOn(page).Length, page.FindComponent<TheDraw>().Instance.Opens.Mix));
        Assert.Empty(page.FindAll(".rz-more, .rz-line .dots, .rz-head .piu-tag"));
        Assert.Equal(["Rename", "How cards are dealt"], page.FindAll(".rz-head [role=menuitem]").Select(row => row.TextContent.Trim()));
        await DrawAsync(page);
        await StrokeAsync(page, "s21 s22");
        await DrawAsync(page);
        Assert.Empty(Sent);
        Mediator.Verify(m => m.Send(It.Is<IBaseRequest>(asked => asked is KeepDrawCommand || asked is DrawMatchCommand || asked is KeepMatchCommand), It.IsAny<CancellationToken>()), Times.Never);

        await PressInTheHeadAsync(page, "Save");
        var save = Assert.IsType<SaveTournamentPresetCommand>(Sent.Single());
        Assert.Equal(("Quarterfinals", MixEnum.Phoenix, "5 level between S21-S22"), (save.Name.ToString(), save.Mix, $"{save.Plan.Buckets.Single().Cards} {save.Plan.Buckets.Single().Filter}"));
        Assert.Equal(["go ?preset=Quarterfinals", "leave "], Steps);
        Assert.Equal(Window, JSInterop.Invocations["opens"].Single().Arguments[0]);
        Assert.Empty(Said);
        Assert.Equal(["Quarterfinals: 5 S21–S22 Phoenix"], RowsIn(page, "#rz-rounds"));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-031")]
    [Trait("Verifies", "RAND-029")]
    public async Task WhatIsHalfTypedCountsOnSaveAndAFilterNobodyCanReadIsNotSaved()
    {
        Holds(TournamentRole.HeadTournamentOrganizer);
        Rounds.Add(AWaiting("Pools"));
        var page = Open("?preset=Pools");
        Assert.Equal((3, MixEnum.Phoenix2), (CardsOn(page).Length, page.FindComponent<TheDraw>().Instance.Opens.Mix));

        await WriteAsync(page, "level = S20 and bpm = fast", isDone: false);
        await PressInTheHeadAsync(page, "Save");
        Assert.Empty(Sent);
        Assert.Equal("Pools", page.Find(".rz-head h1").TextContent);

        await WriteAsync(page, "level = S20 and bpm > 1", isDone: false);
        Assert.Equal("level = S20", page.FindComponent<TheDraw>().Instance.Lies.Draw.Plan.Buckets[0].Filter);
        await PressInTheHeadAsync(page, "Save");
        Assert.Equal("level = S20 and bpm > 1", Assert.IsType<SaveTournamentPresetCommand>(Sent.Single()).Plan.Buckets.Single().Filter);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "TDRAW-031")]
    public async Task WhoeverLeavesWithoutSaveIsToldAndTheMessagesSaveStillWorks(bool byThePagesWayBack)
    {
        Holds(TournamentRole.TournamentOrganizer);
        Rounds.AddRange([ARound("Quarterfinals", "level = S20", 5), AWaiting("Finals")]);
        var page = Open("?preset=Quarterfinals");
        await StrokeAsync(page, "s21");

        if (byThePagesWayBack) await PressAsync(page, ".rz-back");
        else await page.InvokeAsync(() => page.Instance.Went($"/Tournament/{Tournament}"));

        var message = JSInterop.Messages().Single();
        Assert.Equal(("Quarterfinals isn’t saved", 0), (message.Words, Sent.Count));
        Assert.Equal("Quarterfinals: 5 S20", RowsIn(page)[0]);
        await JSInterop.PressInAMessage(page, "TryAgain", message.Act);
        page.WaitForAssertion(() => Assert.Equal("Quarterfinals: 5 S21", RowsIn(page)[0]));

        foreach (var preset in new[] { "Quarterfinals", "Finals" })
        {
            await PressAsync(page, ".rz-first .piu-listrow button", button => button.TextContent.Trim() == (preset == "Finals" ? "Set the draw" : preset));
            await DrawAsync(page);
            await PressAsync(page, ".rz-back");
        }

        Assert.Single(JSInterop.Messages());
        Assert.Single(Sent);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-004")]
    [Trait("Verifies", "TDRAW-031")]
    public async Task WhoeverComesFromNewMatchGoesBackThereAfterSaveWithWhosPlayingStillTyped()
    {
        Holds(TournamentRole.TournamentOrganizer);
        Rounds.AddRange([AWaiting("Pools"), ARound("Teams", "level = S20", 5), AWaiting("Finals")]);
        AMatch("Teams #1");
        var page = Open();
        await TurnAsync(page, NewMatch.Name, true);
        Assert.Equal(["Teams", "Pools", "Finals", "Set it up on the page"], page.FindAll("#rz-new .title").Select(row => row.TextContent));
        Assert.Equal("Set the draw", page.FindAll("#rz-new .note")[1].TextContent);
        await page.Find("#rz-new input").ChangeAsync(new ChangeEventArgs { Value = "Pool A" });

        await PressAsync(page, "#rz-new button.title", row => row.TextContent == "Pools");
        Assert.Equal("Pools", page.Find(".rz-head h1").TextContent);
        await PressInTheHeadAsync(page, "Save");

        Assert.Equal((NewMatch.Name, 1), (JSInterop.Invocations["opens"].Single().Arguments[0], Sent.Count));
        Assert.Equal("Pool A", page.Find("#rz-new input").GetAttribute("value"));
        Assert.Equal(["Teams", "Pools", "Finals", "Set it up on the page"], page.FindAll("#rz-new .title").Select(row => row.TextContent));
        await PickARoundAsync(page, "Pools");
        Assert.Equal(("Pools #1", "Pool A"), (Newest!.Name, Newest.WhosPlaying));

        Holds(TournamentRole.Assistant);
        Assert.Equal(["Pools", "Teams", "Set it up on the page"], Open().FindAll("#rz-new .title").Select(row => row.TextContent));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-031")]
    public async Task ANewNameIsRefusedWhereAnotherPresetHasIt()
    {
        Holds(TournamentRole.TournamentOrganizer);
        Rounds.AddRange([ARound("Pools", "level = S20", 5), AWaiting("Finals")]);
        var page = Open("?preset=Pools");
        await StrokeAsync(page, "s21");

        await RenameAsync(page, "finals");
        Assert.Equal("A preset with this name already exists.", page.Find("#rz-rename .error").TextContent.Trim());
        await RenameAsync(page, "  ");
        Assert.Equal("Give it a name.", page.Find("#rz-rename .error").TextContent.Trim());
        await RenameAsync(page, " Pool stage & more ");

        Assert.Equal((2, "Pool stage & more", "turn ?preset=Pool%20stage%20%26%20more"), (Sent.Count, page.Find(".rz-head h1").TextContent, Steps.Single()));
        await PressInTheHeadAsync(page, "Save");
        Assert.Equal(["Pool stage & more: 5 S21", "Finals: Set the draw"], RowsIn(page));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    [Trait("Verifies", "TDRAW-024")]
    public async Task AMatchsDrawIsSavedAsAPresetOfTheTournamentByAnOrganizer()
    {
        Holds(TournamentRole.TournamentOrganizer);
        Rounds.Add(ARound("Finals", "level = S15", 5));
        var match = AMatch("Quarterfinals #1", mix: MixEnum.Phoenix);
        var page = Open(At(match) + "?on=draw");

        await SaveAsync(page, " Top 16 ");
        await SaveAsync(page, "finals");

        Assert.Equal(["Saved as preset: Top 16", "The preset finals is this draw now"], Said);
        Assert.Equal(["Finals Phoenix level >= S20", "Top 16 Phoenix level >= S20"], Rounds.Select(round => $"{round.SettingsName} {round.Mix} {round.Plan!.Buckets.Single().Filter}"));
        Assert.Empty(Presets);
        Assert.Equal(match, Now(match));

        Holds(TournamentRole.Assistant);
        Assert.DoesNotContain("Save as preset", Open(At(match) + "?on=draw").Markup);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-016")]
    [Trait("Verifies", "TDRAW-006")]
    public async Task WhoeverHasLostTheirRoleReadsWhyAndThePresetsGo()
    {
        Holds(TournamentRole.TournamentOrganizer);
        Rounds.Add(ARound("Pools", "level = S20", 5));
        var page = Open("?preset=Pools");
        await StrokeAsync(page, "s21");
        Holds(null);
        Refusal = new NotAuthorizedException("manage this tournament's randomizer settings");

        await PressInTheHeadAsync(page, "Save");

        Assert.Equal([Refused], Said);
        page.WaitForAssertion(() => Assert.Equal("No matches yet", page.Find(".rz-none").TextContent));
        Assert.Empty(page.FindAll(".rz-first, .rz[data-made], [commandfor=rz-new]"));
        Assert.Equal("level = S20", Rounds.Single().Plan!.Buckets.Single().Filter);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    [Trait("Verifies", "TDRAW-016")]
    public async Task APresetTooManyIsRefusedAndWhatIsReadIsNeverMoreThanThirty()
    {
        Holds(TournamentRole.TournamentOrganizer);
        Rounds.AddRange(Enumerable.Range(1, 40).Select(number => ARound($"Round {number}", "level = S20", 5)));
        var page = Open();
        Assert.Equal(30, page.FindAll(".rz-their .piu-listrow").Count);
        Refusal = new RandomizerException("A tournament has 30 presets at most.");

        await TypeAsync(page, "One more");

        Assert.Equal(["A tournament has 30 presets at most."], Said);
        Assert.Equal(40, Rounds.Count);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-006")]
    public async Task APageThatIsGoneWorksNoFurtherPresetOut()
    {
        Rounds.AddRange(Enumerable.Range(1, 20).Select(number => ARound($"Round {number}", $"level = S20 and noteCount <> {number}", 5)));
        var (asked, isGone) = (0, new TaskCompletionSource());
        Mediator.Setup(m => m.Send(It.IsAny<GetNextDealQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() =>
        {
            if (++asked == 2)
                SynchronizationContext.Current!.Post(_ =>
                {
                    DisposeComponents();
                    isGone.SetResult();
                }, null);
            return new NextDeal([], true, []);
        });
        Address($"/Tournament/{Tournament}");

        RenderComponent<TheTournament>(p => p.Add(t => t.TournamentId, Tournament).Add(t => t.Name, "Bumble Bee Brawl"));

        await isGone.Task.WaitAsync(TimeSpan.FromSeconds(20));
        await Renderer.Dispatcher.InvokeAsync(() => { });
        Assert.Equal(2, asked);
    }

    [Theory]
    [InlineData(TournamentRole.Assistant, 42ul, true)]
    [InlineData(TournamentRole.HeadTournamentOrganizer, 42ul, true)]
    [InlineData(TournamentRole.Assistant, null, false)]
    [InlineData(null, 42ul, false)]
    [Trait("Verifies", "TDRAW-014")]
    [Trait("Verifies", "TDRAW-002")]
    public async Task AMatchIsPushedToDiscordWhereThereIsAChannel(TournamentRole? role, ulong? channel, bool isOffered)
    {
        Holds(role);
        Channel = channel;
        Does<PushDrawToDiscordCommand>(asked =>
        {
            Sent.Add(asked);
            return Refusal == null ? Task.CompletedTask : Task.FromException(Refusal);
        });
        foreach (var match in new[] { AMatch("Quarterfinals #1"), AMatch("Pools #1", drawn: 90, ended: 50) })
        {
            var page = Open(At(match));
            Assert.Equal(isOffered, page.FindAll("[role=menuitem]").Any(row => row.TextContent.Trim() == "Push to Discord"));
            if (!isOffered) continue;
            await PressAsync(page, ".rz-acts [role=menuitem]", row => row.TextContent.Trim() == "Push to Discord");
            Assert.Equal((new PushDrawToDiscordCommand(match.Id), "Draw pushed to Discord"), (Sent[^1], Said[^1]));
        }

        if (!isOffered) return;
        Refusal = new RandomizerException("No Discord channel is configured for this tournament.");
        var last = Open(At(AMatch("Finals #1")));
        await PressAsync(last, ".rz-acts [role=menuitem]", row => row.TextContent.Trim() == "Push to Discord");
        Assert.Equal("No Discord channel is configured for this tournament.", Said[^1]);
    }

    private static SavedRandomizerSettings AWaiting(string name, MixEnum mix = MixEnum.Phoenix2) => new(name, new RandomSettings(), mix);

    private static SavedRandomizerSettings FromBefore(string name, int cards, int order, int[] singles, int[] doubles, Action<RandomSettings>? more = null)
    {
        var settings = new RandomSettings { Count = cards, Ordering = (RandomSettings.ResultsOrdering)order };
        settings.SongTypeWeights[SongType.Arcade] = 1;
        if (doubles.Length > 0) settings.SongTypeWeights[SongType.Remix] = 1;
        foreach (var level in singles) settings.LevelWeights[level] = 1;
        foreach (var level in doubles) settings.DoubleLevelWeights[level] = 1;
        more?.Invoke(settings);
        return new SavedRandomizerSettings(name, settings, MixEnum.Phoenix2, OldSettings.ToPlan(settings));
    }

    private void Own(string name, string filter, int cards, MixEnum mix = MixEnum.Phoenix2) => Presets.Add(ARound(name, filter, cards, mix));

    private static string[] NamesIn(IRenderedFragment page) => page.FindAll(".rz-names button").Select(button => button.TextContent).ToArray();

    private static string[] MenuOf(IRenderedFragment page) => page.FindAll(".rz-menu [role=menuitem]").Select(row => row.TextContent.Trim()).ToArray();

    private static string[] RowsIn(IRenderedFragment page, string within = ".rz-their") => page.FindAll($"{within} .piu-listrow").Select(row =>
    {
        var draws = string.Join(", ", row.QuerySelectorAll(".one").Select(one => $"{one.QuerySelector("b")!.TextContent} {one.QuerySelector(".piu-levelspan")!.GetAttribute("aria-label")} {one.QuerySelector("small")?.TextContent}".TrimEnd()));
        return $"{row.QuerySelector(".title")!.TextContent.Trim()}: {(draws.Length > 0 ? draws : row.QuerySelector(".acts > .piu-btn")?.TextContent.Trim())} {row.QuerySelector(".rz-on-mix")?.TextContent}".TrimEnd();
    }).ToArray();

    private Task PressInTheHeadAsync(IRenderedFragment page, string words) => PressAsync(page, ".rz-head .piu-actions > .piu-btn", button => button.TextContent.Trim() == words);

    private async Task TypeAsync(IRenderedFragment page, string name)
    {
        Clock.Goes(1);
        await page.InvokeAsync(() => page.Find(".rz-pair input").ChangeAsync(new ChangeEventArgs { Value = name }));
        await PressAsync(page, ".rz-pair .piu-btn");
    }

    private async Task RenameAsync(IRenderedFragment page, string name)
    {
        await TurnAsync(page, SetAPreset.Rename, true);
        await page.InvokeAsync(() => page.Find("#rz-rename input").ChangeAsync(new ChangeEventArgs { Value = name }));
        await PressAsync(page, "#rz-rename .foot button");
    }

    private async Task SaveAsync(IRenderedFragment page, string name)
    {
        await TurnAsync(page, SaveAsPreset.Name, true);
        await page.InvokeAsync(() => page.Find($"#{SaveAsPreset.Name} input").ChangeAsync(new ChangeEventArgs { Value = name }));
        await PressAsync(page, $"#{SaveAsPreset.Name} .foot button");
    }
}
