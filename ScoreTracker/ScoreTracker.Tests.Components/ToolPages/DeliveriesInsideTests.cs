using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;
using ScoreTracker.Web.Pages.CommunityTools;
using Xunit;
using static ScoreTracker.Tests.Components.ToolPages.MadeUpTool;

namespace ScoreTracker.Tests.Components.ToolPages;

public sealed class DeliveriesInsideTests : ToolPageTestBase
{
    private const string Hook = "https://hooks.almanac.example/piu";
    private const string Header = "The header your server checks";
    private const string ServerAddress = "Your server’s address";
    private const string Answers = "The secret your server answers with";
    private const string StopsForTheAddress = "Once you save this, nothing is sent until the new address is verified. What players import in between isn’t sent later.";
    private const string StopsForTheSecret = "Once you save this, nothing is sent until your server has answered with it. What players import in between isn’t sent later.";
    private const string IsPrivate = "That address is on a private network, so PIU Scores won’t deliver to it. Use a public hostname, or run PIU Scores locally to develop against localhost.";
    private const string IsLocked = "Locked: every connected player must agree to it individually, so this can only be turned on while no one is connected.";

    private static readonly string Here = $"{Address}/webhooks";
    private static readonly TimeSpan AMinute = TimeSpan.FromMinutes(1);

    private readonly List<IBaseRequest> _sent = new();

    private static MadeUpTool SetUp(WebhookMode mode = WebhookMode.ScorePush, bool isVerified = true) =>
        new MadeUpTool().Sending(mode, isVerified).With(t => t with { HasOutboundHeaderValue = true, HasVerificationSecret = true, Mixes = [MixEnum.Phoenix2] });

    private static MadeUpTool WithNobody(MadeUpTool tool) => tool.With(t => t with { ConnectedPlayers = 0 });

    private void TheServerKeeps(MadeUpTool tool)
    {
        ThereIs(tool);
        Hears<SetToolOutboundHeaderCommand>(sent => tool.With(t => t with { HasOutboundHeaderValue = t.HasOutboundHeaderValue || !string.IsNullOrWhiteSpace(sent.Value) }));
        Hears<SetToolVerificationSecretCommand>(_ => tool.With(t => t with { HasVerificationSecret = true, WebhookUrlVerifiedAt = null }));
        Hears<SetToolWebhookCommand>(sent => tool.With(t =>
        {
            var address = sent.Mode == WebhookMode.None ? null : new Uri(sent.Url!).ToString();
            return t with { WebhookMode = sent.Mode, WebhookUrl = address, Mixes = sent.Mixes, WebhookUrlVerifiedAt = address == t.WebhookUrl ? t.WebhookUrlVerifiedAt : null };
        }));
        Hears<SendTestDeliveryCommand>(_ => tool.Delivered(TimeSpan.Zero));
    }

    private void Hears<TCommand>(Func<TCommand, MadeUpTool> then) where TCommand : IRequest =>
        Mediator.Setup(m => m.Send(It.IsAny<TCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest sent, CancellationToken _) =>
        {
            _sent.Add(sent);
            ThereIs(then((TCommand)sent));
        });

    private IRenderedComponent<ConsoleWebhooks> OpenDeliveries(MadeUpTool tool, string at = "")
    {
        TheServerKeeps(tool);
        return Open<ConsoleWebhooks>(Here + at);
    }

    private static IElement Field(IRenderedFragment page, string label) =>
        page.FindAll(".tp-steps .piu-field").Single(each => each.QuerySelector("label")?.TextContent.Split(" optional")[0].Trim() == label);

    private static IElement Box(IRenderedFragment page, string label) => Field(page, label).QuerySelector("input")!;

    private static string Typed(IRenderedFragment page, string label) => Box(page, label).GetAttribute("value") ?? "";

    private static string? ErrorAt(IRenderedFragment page, string label) => Field(page, label).QuerySelector(".error")?.TextContent.Trim();

    private static Task TypeAsync(IRenderedFragment page, string label, string words) => Box(page, label).ChangeAsync(new ChangeEventArgs { Value = words });

    private static Task PickAsync(IRenderedFragment page, string card) =>
        page.FindAll(".piu-card-choice input").Single(input => input.GetAttribute("value") == card).ChangeAsync(new ChangeEventArgs { Value = card });

    private static Task TurnAsync(IRenderedFragment page, string mix, bool on) =>
        page.FindAll(".piu-chip").Single(chip => chip.TextContent.Trim() == mix).QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = on });

    private static string[] LitMixes(IRenderedFragment page) => page.FindAll(".piu-chip:has([data-on])").Select(chip => chip.TextContent.Trim()).ToArray();

    private static string[] Steps(IRenderedFragment page) => page.FindAll(".piu-formstep").Select(step => step.GetAttribute("data-state")!).ToArray();

    private static string Bar(IRenderedFragment page) => page.Find(".piu-savebar").GetAttribute("data-state")!;

    private static string BarWords(IRenderedFragment page) => Text(page, ".piu-savebar .words");

    private static Task SaveAsync(IRenderedFragment page) => page.Find("[data-save]").ClickAsync(new MouseEventArgs());

    private static Task UndoAsync(IRenderedFragment page) => page.Find("[data-undo]").ClickAsync(new MouseEventArgs());

    private static IElement Button(IRenderedFragment page, string words) => page.FindAll(".tp-sends button").Single(button => button.TextContent.Trim() == words);

    private static Task PressAsync(IRenderedFragment page, string words) => Button(page, words).ClickAsync(new MouseEventArgs());

    private static string Proof(IRenderedFragment page) => Text(page, "#verify .tp-fact b");

    private static string? WhyNoVerify(IRenderedFragment page) => page.FindAll("#verify .piu-why > small").SingleOrDefault()?.TextContent;

    private static string[] Sent(IRenderedFragment page) => page.FindAll(".tp-sent li").Select(line => $"{line.GetAttribute("data-way")}: {line.QuerySelector("span")!.TextContent} {line.QuerySelector("b")?.TextContent}".Trim()).ToArray();

    private int TimesSentToVerify => Script.Invocations.Count(call => call.Identifier == "goTo" && call.Arguments.SequenceEqual(new object?[] { "verify" }));

    [Fact]
    [Trait("Verifies", "HOOKS-018")]
    public void EveryKindOfDeliveryHasItsWordsItsCodeAndItsTime()
    {
        var page = OpenDeliveries(SetUp().Waits(TimeSpan.Zero).Delivered(AMinute).TimedOut(2 * AMinute).Ran(ToolActivityKind.DeliveryUnreachable, 3 * AMinute)
            .Answered(500, 4 * AMinute).Answered(404, 5 * AMinute).Ran(ToolActivityKind.DeliveryRejected, 6 * AMinute).Calls(40, 7 * AMinute));

        Assert.Equal(new[]
        {
            "waits: On its way", "arrived: Delivered 200", "failed: No answer in 10 seconds", "failed: Couldn’t reach your server", "failed: Your server answered 500", "failed: Your server answered 404", "failed: Not delivered"
        }, Sent(page));
        Assert.Equal(("2026-12-27T15:29:00Z", "datetime"), (page.FindAll(".tp-sent time")[1].GetAttribute("datetime"), page.FindAll(".tp-sent time")[1].GetAttribute("data-as")?.Replace("-", "")));
        Assert.Equal(3, page.FindAll(".tp-sent li > .piu-icon").Select(icon => icon.InnerHtml).Distinct().Count());
        Assert.Equal(new[] { "All", "5 failed" }, Texts(page, ".tp-sent .piu-seg label"));
        Assert.Equal("What fails is tried five times in all, over about an hour. After that it isn’t sent again.", Text(page, ".tp-sent > .quiet"));
        Assert.True(page.Markup.IndexOf("tp-sent\"", StringComparison.Ordinal) < page.Markup.IndexOf("piu-formsteps", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-018")]
    public async Task TheFailedOnesAreAFilterAndAnAddress()
    {
        var page = OpenDeliveries(SetUp().Answered(500, AMinute).Delivered(2 * AMinute).TimedOut(3 * AMinute));
        Assert.Equal(3, Sent(page).Length);

        await page.FindAll(".tp-sent .piu-seg input")[1].ChangeAsync(new ChangeEventArgs { Value = "2 failed" });
        Assert.Equal(new[] { "failed: Your server answered 500", "failed: No answer in 10 seconds" }, Sent(page));
        await page.FindAll(".tp-sent .piu-seg input")[0].ChangeAsync(new ChangeEventArgs { Value = "All" });
        Assert.Equal(3, Sent(page).Length);

        var shown = page.FindComponent<ToolPage>();
        await page.InvokeAsync(() => shown.Instance.Turn($"http://localhost{Here}#failed"));
        Assert.Equal(2, Sent(page).Length);
        await page.InvokeAsync(() => shown.Instance.Turn($"http://localhost{Here}"));
        Assert.Equal(3, Sent(page).Length);

        Assert.Equal(2, Sent(Open<ConsoleWebhooks>($"{Here}#failed")).Length);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-018")]
    public void TheListHoldsFiftyAndNothingStandsThereBeforeTheFirst()
    {
        var busy = OpenDeliveries(Enumerable.Range(0, 60).Aggregate(SetUp(), (tool, at) => tool.Delivered(at * AMinute)));
        Assert.Equal(50, Sent(busy).Length);
        Assert.Empty(busy.FindAll(".tp-sent .piu-seg, .tp-sent > .quiet"));

        Assert.Empty(OpenDeliveries(SetUp().Calls(12, AMinute)).FindAll(".tp-sent"));
        Assert.Empty(OpenDeliveries(SetUp(isVerified: false)).FindAll(".tp-went"));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-018")]
    [Trait("Verifies", "HOOKS-015")]
    public void ASessionToolReadsThatASessionIsHandedOverOnceAndHasNoTest()
    {
        var page = OpenDeliveries(SetUp(WebhookMode.PiuGameSession).Answered(500, AMinute));

        Assert.Equal("A session is handed over once. What failed isn’t sent again.", Text(page, ".tp-sent > .quiet"));
        Assert.True(Button(page, "Send a test").HasAttribute("disabled"));
        Assert.Equal("Not for a PIUGame session tool: a session is never written down, so there’s nothing to test with.", Text(page, ".tp-test .quiet"));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-002")]
    [Trait("Verifies", "HOOKS-018")]
    public async Task WithNothingPickedOnlyTheFourCardsStand()
    {
        var page = OpenDeliveries(new MadeUpTool().With(t => t with { ConnectedPlayers = 0 }).Answered(500, AMinute));

        Assert.Equal(new[]
        {
            "Nothing: You call the API when you want it.",
            "Score Push: The first 100 scores of an import arrive. When there are more, a link says where to ask for the rest with your key.",
            "Player ping: Just “this player imported”. You come and fetch what you need.",
            "PIUGame session: The piugame.com session key is forwarded so you run your own import."
        }, page.FindAll(".piu-card-choice").Select(card => $"{card.QuerySelector("b")!.TextContent}: {card.QuerySelector("p")!.TextContent}"));
        Assert.Equal(("Nothing", "optional"), (page.Find(".piu-card-choice input[data-on]").GetAttribute("value"), Assert.Single(Steps(page))));
        Assert.Empty(page.FindAll(".tp-went, .tp-code"));

        await PickAsync(page, "Score Push");
        Assert.Equal(new[] { "changed", "done", "optional", "open", "open", "open" }, Steps(page));
        Assert.Equal("failed: Your server answered 500", Assert.Single(Sent(page)));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-018")]
    public void SeeThemLeadsToTheFailedOnesEvenWhenNothingIsSentAnyMore()
    {
        var page = OpenDeliveries(new MadeUpTool().Answered(500, AMinute).Delivered(2 * AMinute), "#failed");

        Assert.Equal("failed: Your server answered 500", Assert.Single(Sent(page)));
        Assert.Single(Steps(page));
        Assert.Empty(page.FindAll(".tp-test, .tp-code"));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-002")]
    [Trait("Verifies", "HOOKS-007")]
    public async Task WhatNothingHidesIsNeitherCountedNorSaved()
    {
        var page = OpenDeliveries(SetUp());
        await TypeAsync(page, Header, "a made-up value");
        await TypeAsync(page, Answers, "a made-up answer");
        await TypeAsync(page, ServerAddress, "not an address");
        Assert.Equal("3 changes", BarWords(page));

        await PickAsync(page, "Nothing");
        Assert.Equal("1 change", BarWords(page));
        await SaveAsync(page);

        Assert.Equal(new IBaseRequest[] { new SetToolOutboundHeaderCommand(Id, "") }, _sent.Take(1));
        var saved = Assert.IsType<SetToolWebhookCommand>(Assert.Single(_sent.Skip(1)));
        Assert.Equal((WebhookMode.None, null), (saved.Mode, saved.Url));
        Assert.Equal(("saved", 0), (Bar(page), TimesSentToVerify));
        Assert.Single(Steps(page));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-014")]
    public async Task OnlyTheFourMixesThatSendAreOfferedAndAnOlderOneUntilItIsTakenOut()
    {
        var page = OpenDeliveries(SetUp());
        Assert.Equal(new[] { "Phoenix 2", "Rise", "Rise Arcade", "Phoenix" }, Texts(page, ".piu-chip"));
        Assert.Equal("Phoenix 2", Assert.Single(LitMixes(page)));
        Assert.Contains("XX and older mixes never send anything.", page.Markup);

        page = OpenDeliveries(SetUp().With(t => t with { Mixes = [MixEnum.Prime2] }));
        Assert.Equal(new[] { "Phoenix 2", "Rise", "Rise Arcade", "Phoenix", "Prime 2" }, Texts(page, ".piu-chip"));
        Assert.Equal("Prime 2", Assert.Single(LitMixes(page)));
        Assert.Contains("XX and older mixes never send anything, so those can go.", page.Markup);

        await TurnAsync(page, "Prime 2", false);
        await TurnAsync(page, "Rise", true);
        Assert.Contains("Prime 2", Texts(page, ".piu-chip"));
        Assert.Equal(("1 change", "changed"), (BarWords(page), Steps(page)[1]));
        await SaveAsync(page);

        Assert.Equal(new[] { MixEnum.Rise }, _sent.OfType<SetToolWebhookCommand>().Single().Mixes);
        Assert.Equal(new[] { "Phoenix 2", "Rise", "Rise Arcade", "Phoenix" }, Texts(page, ".piu-chip"));
        Assert.Equal("Rise", Assert.Single(LitMixes(page)));
        Assert.Equal(("saved", "Verified 27 Oct 2026 UTC"), (Bar(page), Proof(page)));
    }

    [Theory]
    [Trait("Verifies", "HOOKS-015")]
    [InlineData(WebhookMode.ScorePush, "One delivery about you, marked as a test, with ten made-up scores.")]
    [InlineData(WebhookMode.PlayerPing, "One delivery about you, marked as a test.")]
    public async Task SendATestWaitsForTheServerAndItsAnswerIsTheFirstLine(WebhookMode mode, string says)
    {
        var tool = SetUp(mode).Answered(500, AMinute);
        var page = OpenDeliveries(tool, "#failed");
        Assert.Equal(says, Text(page, ".tp-test .quiet"));
        var answer = new TaskCompletionSource();
        Mediator.Setup(m => m.Send(It.IsAny<SendTestDeliveryCommand>(), It.IsAny<CancellationToken>())).Returns(async (IRequest sent, CancellationToken _) =>
        {
            _sent.Add(sent);
            await answer.Task;
            ThereIs(tool.Delivered(TimeSpan.Zero));
        });

        var press = PressAsync(page, "Send a test");
        Assert.Equal("true", Button(page, "Send a test").GetAttribute("aria-busy"));
        await PressAsync(page, "Send a test");
        Assert.Empty(JSInterop.Messages());
        answer.SetResult();
        await press;

        Assert.Equal(new SendTestDeliveryCommand(Id, MixEnum.Phoenix2, UseMyLastImport: false), Assert.Single(_sent));
        Assert.Equal(new[] { "arrived: Delivered 200", "failed: Your server answered 500" }, Sent(page));
        Assert.Equal("Test sent to hooks.almanac.example. What came back is in the list.", Assert.Single(JSInterop.Messages()).Words);
        Assert.Null(Button(page, "Send a test").GetAttribute("aria-busy"));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-015")]
    public async Task ATestWaitsUntilEverythingIsSaved()
    {
        var page = OpenDeliveries(SetUp());

        foreach (var change in new Func<Task>[]
                 {
                     () => TypeAsync(page, Header, "a made-up value"), () => TypeAsync(page, ServerAddress, "https://new.example/hook"), () => TypeAsync(page, Answers, "a made-up answer"),
                     () => TurnAsync(page, "Rise", true), () => PickAsync(page, "Player ping")
                 })
        {
            Assert.False(Button(page, "Send a test").HasAttribute("disabled"));
            await change();
            Assert.True(Button(page, "Send a test").HasAttribute("disabled"));
            Assert.Equal("Save first. A test goes to what’s saved: hooks.almanac.example.", Text(page, ".tp-test .quiet"));
            await UndoAsync(page);
        }

        Assert.Empty(_sent);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-001")]
    [Trait("Verifies", "HOOKS-015")]
    public void TheMaintainerHasTheSettingsOfSomebodyElsesToolAndNoTest()
    {
        SignedInAs(Owner.Id, "Owner");

        var page = OpenDeliveries(SetUp().Delivered(AMinute));

        Assert.Equal(6, Steps(page).Length);
        Assert.False(Button(page, "Verify again").HasAttribute("disabled"));
        Assert.Empty(page.FindAll(".tp-test"));
        Assert.Single(Sent(page));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-009")]
    [Trait("Verifies", "HOOKS-008")]
    public async Task ANewAddressOrSecretSaysBeforeSaveThatNothingIsSentUntilItIsVerified()
    {
        var page = OpenDeliveries(SetUp());
        Assert.Empty(page.FindAll(".tp-stops"));

        await TypeAsync(page, ServerAddress, "https://new.example/hook");
        Assert.Equal(StopsForTheAddress, Assert.Single(Texts(page, ".tp-stops")));
        await TypeAsync(page, Answers, "a made-up answer");
        Assert.Equal(new[] { StopsForTheAddress, StopsForTheSecret }, Texts(page, ".tp-stops"));
        Assert.Equal(new[] { "done", "done", "done", "changed", "changed", "open" }, Steps(page));
        Assert.Equal("Save first. What you changed has to be verified again.", WhyNoVerify(page));
        Assert.True(Button(page, "Verify again").HasAttribute("disabled"));

        Assert.Empty(_sent);
        page = OpenDeliveries(SetUp(isVerified: false));
        await TypeAsync(page, ServerAddress, "https://new.example/hook");
        Assert.Empty(page.FindAll(".tp-stops"));
        Assert.Equal("Save first.", WhyNoVerify(page));
    }

    [Theory]
    [Trait("Verifies", "HOOKS-009")]
    [InlineData("https://almanac.example/", "https://almanac.example", false)]
    [InlineData("https://almanac.example/piu", "https://ALMANAC.example/piu ", false)]
    [InlineData("https://almanac.example/piu", "https://almanac.example/PIU", true)]
    [InlineData("https://almanac.example/piu", "http://almanac.example/piu", true)]
    public async Task OnlyAnotherAddressIsAChange(string saved, string typed, bool isAnother)
    {
        var page = OpenDeliveries(SetUp().With(t => t with { WebhookUrl = saved }));

        await TypeAsync(page, ServerAddress, typed);

        Assert.Equal(isAnother ? "changed" : "none", Bar(page));
        Assert.Equal(isAnother, page.FindAll(".tp-stops").Count > 0);
        Assert.Equal(isAnother, Button(page, "Verify again").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-009")]
    public async Task SaveStoresTheHeaderThenTheSecretThenTheRestAndStandsAtVerify()
    {
        var page = OpenDeliveries(WithNobody(new MadeUpTool()));
        await PickAsync(page, "Score Push");
        Assert.Equal("Save a verification secret first.", WhyNoVerify(page));
        await TurnAsync(page, "Phoenix 2", true);
        await TypeAsync(page, Header, " a made-up value ");
        await TypeAsync(page, ServerAddress, " https://almanac.example ");
        await TypeAsync(page, Answers, " a made-up answer ");
        Assert.Equal(new[] { "changed", "changed", "changed", "changed", "changed", "open" }, Steps(page));
        Assert.Equal(("5 changes", "Save first."), (BarWords(page), WhyNoVerify(page)));

        await SaveAsync(page);

        Assert.Equal(new IBaseRequest[] { new SetToolOutboundHeaderCommand(Id, "a made-up value"), new SetToolVerificationSecretCommand(Id, "a made-up answer") }, _sent.Take(2));
        var last = Assert.IsType<SetToolWebhookCommand>(Assert.Single(_sent.Skip(2)));
        Assert.Equal((Id, WebhookMode.ScorePush, "https://almanac.example", MixEnum.Phoenix2), (last.ToolId, last.Mode, last.Url, Assert.Single(last.Mixes)));
        Assert.Equal(new[] { "done", "done", "done", "done", "done", "open" }, Steps(page));
        Assert.Equal(("saved", "Not verified — nothing is being sent", 1), (Bar(page), Proof(page), TimesSentToVerify));
        Assert.Equal("Verify", page.Find("#verify button").TextContent.Trim());
        Assert.Equal((null, "primary"), (WhyNoVerify(page), Button(page, "Verify").GetAttribute("data-kind")));
        Assert.Equal("https://almanac.example/", Typed(page, ServerAddress));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-009")]
    [Trait("Verifies", "HOOKS-007")]
    public async Task ASaveThatKeepsTheAddressKeepsItsProofAndTheHeader()
    {
        var page = OpenDeliveries(SetUp());
        await PickAsync(page, "Player ping");

        await SaveAsync(page);

        Assert.Equal(new[] { typeof(SetToolOutboundHeaderCommand), typeof(SetToolWebhookCommand) }, _sent.Select(sent => sent.GetType()));
        Assert.Equal("", ((SetToolOutboundHeaderCommand)_sent[0]).Value);
        Assert.Equal(("saved", "Verified 27 Oct 2026 UTC", 0), (Bar(page), Proof(page), TimesSentToVerify));
        Assert.Equal("Player ping", page.Find(".piu-card-choice input[data-on]").GetAttribute("value"));
    }

    [Theory]
    [Trait("Verifies", "HOOKS-010")]
    [InlineData(nameof(WebhookFailureReason.Timeout), null, "No answer in 10 seconds.")]
    [InlineData(nameof(WebhookFailureReason.DnsFailure), null, "Its address wasn’t found.")]
    [InlineData(nameof(WebhookFailureReason.TlsFailure), null, "The secure connection failed.")]
    [InlineData(nameof(WebhookFailureReason.RefusedTarget), null, "That address is on a private network.")]
    [InlineData(nameof(WebhookFailureReason.InvalidResponse), 200, "It answered 200, but without the secret.")]
    [InlineData(nameof(WebhookFailureReason.InvalidResponse), null, "It couldn’t be reached.")]
    [InlineData(nameof(WebhookFailureReason.ClientError), 404, "It answered 404.")]
    [InlineData(nameof(WebhookFailureReason.ServerError), 503, "It answered 503.")]
    public async Task ACheckThatFailsSaysWhyInWords(string reason, int? code, string says)
    {
        var page = OpenDeliveries(SetUp());
        Mediator.Setup(m => m.Send(new VerifyToolWebhookCommand(Id), It.IsAny<CancellationToken>())).ReturnsAsync(new WebhookVerificationResult(false, reason, code, "<b>what a stranger wrote</b>"));

        await PressAsync(page, "Verify again");

        Assert.Equal(("That didn’t pass", $"{says} What was verified before stays as it was."), (Text(page, "#verify .piu-notice b"), Text(page, "#verify .piu-notice p")));
        Assert.Equal(("alert", "Verified 27 Oct 2026 UTC"), (page.Find("#verify .piu-notice").GetAttribute("role"), Proof(page)));
        Assert.DoesNotContain("stranger", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-010")]
    public async Task ACheckThatPassesSaysThatDeliveriesAreOnAndTheTestIsThere()
    {
        var tool = SetUp(isVerified: false);
        var page = OpenDeliveries(tool);
        Assert.Empty(page.FindAll(".tp-test"));
        var answer = new TaskCompletionSource();
        Mediator.Setup(m => m.Send(new VerifyToolWebhookCommand(Id), It.IsAny<CancellationToken>())).Returns(async () =>
        {
            await answer.Task;
            ThereIs(tool.With(t => t with { WebhookUrlVerifiedAt = Now }));
            return new WebhookVerificationResult(true, null, 200, null);
        });

        var press = PressAsync(page, "Verify");
        Assert.Equal("true", Button(page, "Verify").GetAttribute("aria-busy"));
        answer.SetResult();
        await press;

        Assert.Equal(("Verified — deliveries are on.", "done"), (Proof(page), Steps(page)[^1]));
        Assert.Equal((null, "secondary"), (Button(page, "Verify again").GetAttribute("aria-busy"), Button(page, "Verify again").GetAttribute("data-kind")));
        Assert.Single(page.FindAll(".tp-test"));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-005")]
    [Trait("Verifies", "HOOKS-010")]
    public async Task ACheckThatIsRefusedSaysSoInThePagesOwnWords()
    {
        var page = OpenDeliveries(SetUp());
        Mediator.Setup(m => m.Send(new VerifyToolWebhookCommand(Id), It.IsAny<CancellationToken>())).ThrowsAsync(new PrivateWebhookAddressException("The server's own sentence."));

        await PressAsync(page, "Verify again");

        Assert.Equal((IsPrivate, "danger"), (JSInterop.Messages().Single().Words, JSInterop.Messages().Single().Tone));
        Assert.Empty(page.FindAll("#verify .piu-notice"));
        Assert.Null(Button(page, "Verify again").GetAttribute("aria-busy"));
    }

    [Theory]
    [Trait("Verifies", "HOOKS-009")]
    [Trait("Verifies", "HOOKS-010")]
    [InlineData(false, "Not verified — nothing is being sent")]
    [InlineData(true, "Verified 27 Oct 2026 UTC")]
    public async Task ACheckThatWasStillRunningSaysNothingAboutTheAddressSavedAfterIt(bool isRefused, string proof)
    {
        var page = OpenDeliveries(SetUp());
        var answer = new TaskCompletionSource<WebhookVerificationResult>();
        Mediator.Setup(m => m.Send(new VerifyToolWebhookCommand(Id), It.IsAny<CancellationToken>())).Returns(answer.Task);
        if (isRefused) Mediator.Setup(m => m.Send(It.IsAny<SetToolWebhookCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new PrivateWebhookAddressException("The server's own sentence."));

        var check = PressAsync(page, "Verify again");
        await TypeAsync(page, ServerAddress, "https://new.example/hook");
        var save = SaveAsync(page);
        Assert.Empty(_sent);
        answer.SetResult(new WebhookVerificationResult(false, nameof(WebhookFailureReason.Timeout), null, null));
        await check;
        await save;

        Assert.Equal(("https://new.example/hook", proof), (Typed(page, ServerAddress), Proof(page)));
        Assert.Empty(page.FindAll("#verify .piu-notice"));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-005")]
    [Trait("Verifies", "HOOKS-009")]
    public async Task ARefusedAddressLeavesTheHeaderAndTheSecretSavedAndShowsTheToolAsItIs()
    {
        var page = OpenDeliveries(SetUp().With(t => t with { HasOutboundHeaderValue = false }));
        Mediator.Setup(m => m.Send(It.IsAny<SetToolWebhookCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new PrivateWebhookAddressException("The server's own sentence."));
        await TypeAsync(page, Header, "a made-up value");
        await TypeAsync(page, Answers, "a made-up answer");
        await TypeAsync(page, ServerAddress, "https://inside.example/hook");

        await SaveAsync(page);

        Assert.Equal(new IBaseRequest[] { new SetToolOutboundHeaderCommand(Id, "a made-up value"), new SetToolVerificationSecretCommand(Id, "a made-up answer") }, _sent);
        Assert.Equal((IsPrivate, "https://inside.example/hook"), (ErrorAt(page, ServerAddress), Typed(page, ServerAddress)));
        Assert.Equal(("problems", "1 thing to fix", 0), (Bar(page), BarWords(page), TimesSentToVerify));
        Assert.Equal(("", "", 2), (Typed(page, Header), Typed(page, Answers), page.FindAll(".tp-kept > .piu-tag").Count));
        Assert.Equal(("Not verified — nothing is being sent", "Not verified"), (Proof(page), Text(page, "[data-strand=hooks] .now")));
        Assert.DoesNotContain("The server's own sentence.", page.Markup);

        await UndoAsync(page);
        Assert.Equal(("none", Hook, null), (Bar(page), Typed(page, ServerAddress), ErrorAt(page, ServerAddress)));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-003")]
    [Trait("Verifies", "PGSESS-006")]
    public async Task SomebodyWhoConnectsMeanwhileLocksTheSessionAndTheSaveSaysSo()
    {
        var tool = WithNobody(SetUp());
        var page = OpenDeliveries(tool);
        Mediator.Setup(m => m.Send(It.IsAny<SetToolWebhookCommand>(), It.IsAny<CancellationToken>())).Callback(() => ThereIs(tool.With(t => t with { ConnectedPlayers = 1 })))
            .ThrowsAsync(new PlayersAreConnectedException("The server's own sentence."));
        await PickAsync(page, "PIUGame session");

        await SaveAsync(page);

        Assert.Equal(("failed", IsLocked), (Bar(page), BarWords(page)));
        Assert.True(page.Find(".piu-card-choice input[value='PIUGame session']").HasAttribute("disabled"));
        Assert.Equal("Score Push", Text(page, "[data-strand=hooks] .name"));

        await PickAsync(page, "Player ping");
        Assert.Equal(("changed", "1 change"), (Bar(page), BarWords(page)));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-009")]
    public async Task ASaveThatBreaksSaysSoWithoutSayingWhat()
    {
        var page = OpenDeliveries(SetUp());
        Mediator.Setup(m => m.Send(It.IsAny<SetToolVerificationSecretCommand>(), It.IsAny<CancellationToken>())).Returns(async () =>
        {
            await Task.Yield();
            throw new InvalidOperationException("No server");
        });
        await TypeAsync(page, Header, "a made-up value");
        await TypeAsync(page, Answers, "a made-up answer");

        await SaveAsync(page);

        Assert.Equal(("failed", "That didn’t save. Your changes are still here."), (Bar(page), BarWords(page)));
        Assert.Equal(("", "a made-up answer"), (Typed(page, Header), Typed(page, Answers)));
        Assert.DoesNotContain(_sent, sent => sent is SetToolWebhookCommand);
        Assert.DoesNotContain("No server", page.Markup);
    }

    [Theory]
    [Trait("Verifies", "HOOKS-002")]
    [Trait("Verifies", "HOOKS-004")]
    [InlineData("", "Pick where to deliver, or choose Nothing.")]
    [InlineData("hooks.example.com", "“hooks.example.com” isn’t a valid link. Include https://")]
    [InlineData("ftp://hooks.example.com/score", "“ftp://hooks.example.com/score” isn’t a valid link. Include https://")]
    public async Task AnAddressThatIsNoneIsRefusedAtItsBoxBeforeAnythingIsSaved(string typed, string says)
    {
        var page = OpenDeliveries(SetUp());
        await TypeAsync(page, Header, "a made-up value");
        await TypeAsync(page, ServerAddress, typed);
        Assert.Null(ErrorAt(page, ServerAddress));

        await SaveAsync(page);

        Assert.Equal((says, "problems"), (ErrorAt(page, ServerAddress), Bar(page)));
        Assert.Empty(_sent);

        await TypeAsync(page, ServerAddress, "https://hooks.example.com/score");
        Assert.Equal((null, "changed"), (ErrorAt(page, ServerAddress), Bar(page)));
        await SaveAsync(page);
        Assert.Equal(2, _sent.Count);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-003")]
    [Trait("Verifies", "PGSESS-006")]
    public async Task ThePiuGameSessionIsLockedWhileSomebodyIsConnectedAndNeedsAHeader()
    {
        var page = OpenDeliveries(SetUp());
        var card = page.FindAll(".piu-card-choice")[3];
        Assert.Equal((true, IsLocked), (card.QuerySelector("input")!.HasAttribute("disabled"), card.QuerySelector(".why")!.TextContent));

        page = OpenDeliveries(WithNobody(SetUp()).With(t => t with { HasOutboundHeaderValue = false }));
        Assert.Empty(page.FindAll(".piu-card-choice .why"));
        Assert.EndsWith("optional", Text(page, ".tp-kept label"));
        await PickAsync(page, "PIUGame session");
        Assert.Equal(Header, Text(page, ".tp-kept label"));
        Assert.Equal("open", Steps(page)[2]);

        await SaveAsync(page);
        Assert.Equal(("Header required for PIUGame session, so your server can tell PIU Scores from anyone else.", "problems"), (ErrorAt(page, Header), Bar(page)));
        Assert.Empty(_sent);
        await PickAsync(page, "Player ping");
        Assert.Equal((null, "changed"), (ErrorAt(page, Header), Bar(page)));

        await PickAsync(page, "PIUGame session");
        await TypeAsync(page, Header, "a made-up value");
        await SaveAsync(page);
        Assert.Equal(WebhookMode.PiuGameSession, _sent.OfType<SetToolWebhookCommand>().Single().Mode);
    }

    [Fact]
    [Trait("Verifies", "PGSESS-006")]
    public async Task AToolThatHasTheSessionAlreadyMaySaveWithPlayersAndWithoutAHeader()
    {
        var page = OpenDeliveries(SetUp(WebhookMode.PiuGameSession).With(t => t with { HasOutboundHeaderValue = false, HasVerificationSecret = false }));
        Assert.False(page.FindAll(".piu-card-choice input")[3].HasAttribute("disabled"));
        Assert.Equal(new[] { "done", "done", "open", "done", "open", "done" }, Steps(page));

        await TurnAsync(page, "Phoenix", true);
        await SaveAsync(page);

        Assert.Equal(("saved", 2), (Bar(page), _sent.OfType<SetToolWebhookCommand>().Single().Mixes.Count));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-007")]
    [Trait("Verifies", "HOOKS-008")]
    public async Task ASavedHeaderAndSecretAreSetAndNowhereOnThePage()
    {
        var page = OpenDeliveries(SetUp().With(t => t with { HasOutboundHeaderValue = false, HasVerificationSecret = false }));
        Assert.Empty(page.FindAll(".tp-kept > .piu-tag"));
        await PressAsync(page, "Generate one");
        var made = Text(page, ".tp-steps .piu-code code");
        Assert.Matches("^vfy_[0-9a-f]{48}$", made);
        Assert.Equal((made, "Your new secret"), (Typed(page, Answers), Text(page, ".tp-steps .piu-code .label")));
        Assert.Contains("Copy it into your handler and press Save. Only a hash is kept, so this is the last time you’ll see it here.", page.Markup);
        await TypeAsync(page, Header, "a-made-up-value");
        Assert.Contains("a-made-up-value", page.Markup);

        await SaveAsync(page);

        Assert.Equal(made, _sent.OfType<SetToolVerificationSecretCommand>().Single().Secret);
        Assert.Equal(new[] { "Set", "Set" }, Texts(page, ".tp-kept > .piu-tag"));
        Assert.Equal(("password", "password", "Type a new value to replace it", "Type a new one to replace it"),
            (Box(page, Header).GetAttribute("type"), Box(page, Answers).GetAttribute("type"), Box(page, Header).GetAttribute("placeholder"), Box(page, Answers).GetAttribute("placeholder")));
        Assert.DoesNotContain(made, page.Markup);
        Assert.DoesNotContain("a-made-up-value", page.Markup);
        Assert.DoesNotContain("Your new secret", page.Markup);
        var handedToTheBrowser = JSInterop.Invocations.SelectMany(call => call.Arguments).Select(given => given?.ToString() ?? "").Append(Nav.Uri).ToArray();
        Assert.DoesNotContain(handedToTheBrowser, given => given.Contains(made) || given.Contains("a-made-up-value"));
        Assert.DoesNotContain(JSInterop.Messages(), message => message.Words.Contains(made) || message.Words.Contains("a-made-up-value"));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-008")]
    public async Task AMadeSecretIsShownOnlyWhileItIsTheOneInTheBox()
    {
        var page = OpenDeliveries(SetUp());
        await PressAsync(page, "Generate one");
        Assert.Equal(("1 change", StopsForTheSecret), (BarWords(page), Text(page, ".tp-stops")));

        await TypeAsync(page, Answers, "a made-up answer");
        Assert.Empty(page.FindAll(".tp-steps .piu-code"));

        await PressAsync(page, "Generate one");
        await UndoAsync(page);
        Assert.Empty(page.FindAll(".tp-steps .piu-code"));
        Assert.Equal(("none", ""), (Bar(page), Typed(page, Answers)));
        Assert.Empty(_sent);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-009")]
    public async Task WhatIsTypedWhileItSavesIsStillAChange()
    {
        var page = OpenDeliveries(SetUp());
        var saving = new TaskCompletionSource();
        Mediator.Setup(m => m.Send(It.IsAny<SetToolOutboundHeaderCommand>(), It.IsAny<CancellationToken>())).Returns(saving.Task);
        await TypeAsync(page, Header, "a made-up value");

        var saves = SaveAsync(page);
        await TypeAsync(page, Header, "another one");
        saving.SetResult();
        await saves;

        Assert.Equal(("changed", "1 change", "another one"), (Bar(page), BarWords(page), Typed(page, Header)));
    }

    [Fact]
    public async Task WhatIsTypedAndMadeStandsOnlyInTheSteps()
    {
        var page = OpenDeliveries(SetUp());
        await PressAsync(page, "Generate one");
        await TypeAsync(page, Header, "a-made-up-value");
        await TypeAsync(page, ServerAddress, "hooks.example.com/a-made-up-token");
        await SaveAsync(page);

        foreach (var kept in new[] { Text(page, ".tp-steps .piu-code code"), "a-made-up-value", "a-made-up-token", Hook })
            Assert.All(page.FindAll("*").Where(element => element.Children.Length == 0 && element.OuterHtml.Contains(kept)), element => Assert.NotNull(element.Closest("[data-clarity-mask=true]")));
        Assert.Contains("a-made-up-token", ErrorAt(page, ServerAddress));
    }

    [Fact]
    public async Task TheSampleAndWhereToAskStandBesideTheStepsWhileSomethingIsSent()
    {
        var page = OpenDeliveries(SetUp());

        Assert.Equal(("Answer in your code", "The handler on your server"), (Text(page, ".tp-code h3"), Text(page, ".tp-code .piu-code .label")));
        Assert.Contains("[Route(\"piu\")]", Text(page, ".tp-code pre"));
        Assert.Equal(new[] { "/swagger", $"{Address}/code", "https://discord.gg/AvS5PxnvSN" }, page.FindAll(".tp-code .tk-help a").Select(link => link.GetAttribute("href")));
        Assert.Equal(new[] { "tk-sample", "quiet", "tk-help" }, page.Find(".tp-code").Children.Select(part => part.ClassName));

        await PickAsync(page, "Nothing");
        Assert.Empty(page.FindAll(".tk-sample, .tk-help"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-024")]
    public void AToolThatGetsSessionsHasNoSampleForScoresItNeverGets()
    {
        var page = OpenDeliveries(SetUp(WebhookMode.PiuGameSession));

        Assert.Equal(new[] { "quiet", "tk-help" }, page.Find(".tp-code").Children.Select(part => part.ClassName));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-016")]
    public void ThePageSaysThatADeliveryCanArriveTwice()
    {
        var page = OpenDeliveries(SetUp());

        Assert.Equal("A delivery can arrive twice: when your server got it but answered late or with an error, it is sent again. Its X-PIU-Delivery-Id stays the same, so skip one you’ve already seen. PIUGame session deliveries are never sent again.",
            Text(page, ".tp-code > .quiet"));
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public void WhileTheToggleIsOffTheDeliveriesAreTheOnesOfToday(FeatureState state)
    {
        Toggles.Set(FeatureToggle.CommunityToolsPages, state);
        var tool = SetUp().Page().Tool;
        Mediator.Setup(m => m.Send(It.IsAny<GetMyToolsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { tool });
        Mediator.Setup(m => m.Send(It.IsAny<GetToolQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(tool);

        var page = Open<ConsoleWebhooks>(Here);

        Assert.Empty(page.FindAll(".ct-page"));
        Assert.Contains("Older mixes (28)", page.Markup);
        Assert.Contains("Send a test", page.Markup);
        Mediator.Verify(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
