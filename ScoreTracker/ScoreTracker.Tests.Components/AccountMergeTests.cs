using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using Bunit.Rendering;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Application.Dtos;
using ScoreTracker.Components;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Account.Settings;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Localization;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class AccountMergeTests : AccountTestBase
{
    private static readonly User Nightjar24 = Player("NJAR24", "NJAR #0024");
    private static readonly User Haneul = Player("Haneul");
    private static readonly User Hidden = Player("Hidden", "SECRET", false);

    private readonly Dictionary<Guid, Holding> _holdings = new();
    private readonly Dictionary<Guid, DateTimeOffset> _held = new();
    private readonly List<object> _sent = new();

    private Exception? _refusal;

    public AccountMergeTests()
    {
        Logins = ["Discord", "PiuGame"];
        _holdings[MyId] = new Holding(["Discord", "PiuGame"], new() { [MixEnum.Phoenix2] = 2_314, [MixEnum.Phoenix] = 1_876 }, new RecordDates(On(2023, 2, 17), On(2026, 12, 22)), 98_410);
        _holdings[Nightjar24.Id] = new Holding(["Google"], new() { [MixEnum.Phoenix] = 3_312, [MixEnum.XX] = 1_040 }, new RecordDates(On(2019, 8, 3), On(2025, 5, 11)), 12_204);
        _holdings[Haneul.Id] = new Holding(["Discord"], new(), null, 0);
        _holdings[Hidden.Id] = new Holding(["PiuGame", "Google"], new() { [MixEnum.Prime2] = 1 }, new RecordDates(On(2018, 1, 1), On(2018, 1, 1)), 0);
        Answer<GetMixesWithScoresQuery, IReadOnlyList<MixScoreCount>>(query => new[] { MixEnum.Prime2, MixEnum.XX, MixEnum.Phoenix, MixEnum.Phoenix2 }.Select(mix => new MixScoreCount(mix, _holdings[query.UserId].Kept.GetValueOrDefault(mix), true)).ToArray());
        Answer<GetRecordDatesQuery, RecordDates?>(query => _holdings[query.UserId].Dates);
        Answer<GetPlayerStatsQuery, PlayerStatsRecord>(query => new PlayerStatsRecord(query.UserId, _holdings[query.UserId].Rating, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1));
        Answer<GetUserByIdQuery, User?>(query => new[] { Me, Nightjar24, Haneul, Hidden }.FirstOrDefault(user => user.Id == query.UserId));
        Answer<GetUserSignInProvidersQuery, IEnumerable<string>>(query => _holdings[query.UserId].Logins);
        Answer<GetUndoableMergeEndQuery, DateTimeOffset?>(query => _held.TryGetValue(query.UserId, out var until) ? until : null);
        Answer<SearchForUsersQuery, SearchResultDto<User>>(query =>
        {
            var found = new[] { Haneul, Me, Nightjar24 }.Where(user => user.Name.ToString().Contains(query.SearchText, StringComparison.OrdinalIgnoreCase)).Take(query.Count).ToArray();
            return new SearchResultDto<User>(found, found.Length);
        });
        Answer<GetPiuGameAccountIdentityQuery, PiuGameAccountIdentity>(query => new PiuGameAccountIdentity(query.Username, "ANY", null, []));
        Answer<ExecuteAccountMergeCommand, AccountMergeRecord>(command =>
        {
            _sent.Add(command);
            if (_refusal != null) throw _refusal;
            var merge = new AccountMergeRecord(Guid.NewGuid(), command.SurvivorUserId, command.RetiredUserId, Clock.GetUtcNow(), Clock.GetUtcNow() + AccountMergeRecord.GracePeriod) { MovedProviders = _holdings[command.RetiredUserId].Logins };
            Merges.Add(merge);
            Logins = ["Discord", "Google", "PiuGame"];
            return merge;
        });
        Mediator.Setup(m => m.Send(It.IsAny<UndoAccountMergeCommand>(), It.IsAny<CancellationToken>())).Returns((UndoAccountMergeCommand command, CancellationToken _) =>
        {
            _sent.Add(command);
            if (_refusal != null) throw _refusal;
            Merges.Clear();
            Logins = ["Discord", "PiuGame"];
            return Task.CompletedTask;
        });
    }

    private AccountProofService Proofs => Services.GetRequiredService<AccountProofService>();

    private string PurgeDay => LongDate.Of(DateOnly.FromDateTime((Clock.GetUtcNow() + TimeSpan.FromDays(30)).LocalDateTime));

    private static DateTimeOffset On(int year, int month, int day) => new(year, month, day, 12, 0, 0, TimeSpan.Zero);

    private static User Player(string name, string? tag = null, bool isPublic = true) => new(Guid.NewGuid(), Name.From(name), isPublic, tag, new Uri($"https://example.invalid/{name}.png"), null);

    private void MergedInto(Guid survivor, Guid retired, params string[] moved) =>
        Merges.Add(new AccountMergeRecord(Guid.NewGuid(), survivor, retired, On(2026, 12, 20), On(2027, 1, 19)) { MovedProviders = moved });

    private IRenderedComponent<AccountMerge> Merging(string query = "")
    {
        Nav.NavigateTo($"/Account/Merge{query}");
        return RenderComponent<AccountMerge>();
    }

    private IRenderedComponent<AccountMerge> MergingProved(User other, string query = "")
    {
        Proofs.RecordProof(MyId, other.Id);
        return Merging($"?with={other.Id}{query}");
    }

    private static string Flat(IElement element) => string.Join(" ", Words(element).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string Words(INode node) => node is IElement { ChildNodes.Length: > 0 } element
        ? $"{string.Concat(element.ChildNodes.Select(Words))}{(element.LocalName == "span" ? "" : " ")}"
        : node.TextContent;

    private static string Heading(IRenderedFragment page) => page.Find(".ac-pane figcaption b").TextContent;

    private static string Corner(IRenderedFragment page) => Flat(page.Find(".ac-pane figcaption [role=status]"));

    private static string[] Cards(IRenderedFragment page) => page.FindAll(".ac-acc").Select(Flat).ToArray();

    private static string?[] Fates(IRenderedFragment page) => page.FindAll(".ac-acc").Select(card => card.GetAttribute("data-fate")).ToArray();

    private static string[] Facts(IRenderedFragment page, int card) => page.FindAll(".ac-acc")[card].QuerySelectorAll("dl > div").Select(row => $"{Flat(row.QuerySelector("dt")!)}: {Flat(row.QuerySelector("dd")!)}").ToArray();

    private static string[] List(IRenderedFragment page, int which) => page.FindAll(".ac-lists > div")[which].QuerySelectorAll("h3, li").Select(Flat).ToArray();

    private static IElement Button(IRenderedFragment page, string words, int which = 0) => page.FindAll(".ac-pane .piu-btn").Where(button => Flat(button) == words).ElementAt(which);

    private static Task Press(IRenderedFragment page, string words, int which = 0) => Button(page, words, which).ClickAsync(new MouseEventArgs());

    private static bool Offers(IRenderedFragment page, string words) => page.FindAll(".ac-pane .piu-btn").Any(button => Flat(button) == words);

    private static Task Confirm(IRenderedFragment page, string words) => page.Find(".ac-step .piu-field input").ChangeAsync(new() { Value = words });

    private static Task Look(IRenderedFragment page, string words) => page.InvokeAsync(() => page.Find(".ac-step input[type=search]").ChangeAsync(new() { Value = words }));

    private static async Task SignInWithPiugame(IRenderedFragment page, string username)
    {
        await page.InvokeAsync(() => page.FindComponent<LoginFields>().Instance.ValueChanged.InvokeAsync(new PiuLogin(username, "correct-horse")));
        await page.Find("[data-do=piugame]").ClickAsync(new MouseEventArgs());
    }

    private static void AssertNothingOf(User other, IRenderedFragment page)
    {
        Assert.All(new[] { other.Name.ToString(), other.GameTag?.ToString() ?? "no tag", other.ProfileImage.ToString() }, word => Assert.DoesNotContain(word, page.Markup));
    }

    [Fact]
    [Trait("Verifies", "MERGE-001")]
    [Trait("Verifies", "MERGE-002")]
    public async Task TheOtherAccountIsFoundByItsNameAmongPublicOnesAndNeverMyOwn()
    {
        var page = Merging();
        Assert.Equal(("Merge another account", "Your two accounts", "Only you see this"), (page.Find("dialog .head h2").TextContent, Heading(page), Corner(page)));
        Assert.Equal("For when you ended up with two. Every way to sign in opens the one you keep. Scores don’t move: the other one’s go with it.", page.Find(".ac-lede").TextContent);
        Assert.Equal(new[] { "Phoenix 2: 2,314", "Phoenix: 1,876", "Oldest: 17 Feb 2023 UTC", "Newest: 22 Dec 2026 UTC", "Total Rating: 98,410" }, Facts(page, 0));
        Assert.Equal("Your other account", Cards(page)[1]);
        Assert.Equal("Its username", page.Find("input[type=search]").GetAttribute("aria-label"));
        Assert.Equal("A private account isn’t listed. Connect one of its ways to sign in under Ways to sign in instead, and you’re asked to merge the two.", Flat(page.Find(".ac-step > .ac-note")));

        await Look(page, "N");
        Assert.Equal(new[] { "Haneul", "NJAR24" }, page.FindAll(".ac-step .piu-listrow .title").Select(row => row.TextContent));
        await Look(page, "zzz");
        Assert.Contains("No public account has that in its name.", page.Find(".ac-step").TextContent);
        await Look(page, " ");
        Assert.DoesNotContain("No public account", page.Find(".ac-step").TextContent);
        Assert.Empty(page.FindAll(".ac-step .piu-listrow"));
        Assert.Equal(2, Mediator.Invocations.Count(call => call.Arguments[0] is SearchForUsersQuery));
    }

    [Fact]
    [Trait("Verifies", "MERGE-002")]
    public async Task AnAnswerToAnOlderSearchDoesNotReplaceANewerOne()
    {
        var slow = new TaskCompletionSource<SearchResultDto<User>>();
        Mediator.Setup(m => m.Send(It.Is<SearchForUsersQuery>(q => q.SearchText == "H"), It.IsAny<CancellationToken>())).Returns(slow.Task);
        var page = Merging();

        var first = Look(page, "H");
        await Look(page, "NJAR");
        await page.InvokeAsync(() => slow.SetResult(new SearchResultDto<User>([Haneul], 1)));
        await first;

        Assert.Equal(new[] { "NJAR24" }, page.FindAll(".ac-step .piu-listrow .title").Select(row => row.TextContent));
    }

    [Fact]
    [Trait("Verifies", "MERGE-004")]
    [Trait("Verifies", "MERGE-005")]
    public async Task APublicAccountIsNamedAndHasToBeProvedAndNothingElseOfItIsAsked()
    {
        var page = Merging();
        await Look(page, "NJAR");
        await page.Find(".ac-step .piu-listrow .title").ClickAsync(new MouseEventArgs());

        Assert.Equal("NJAR #0024 The other one Its scores show once you’ve proved it’s yours.", Cards(page)[1]);
        Assert.Equal("Show that NJAR #0024 is yours Sign in to it one of its own ways. You stay signed in as NIGHTJAR.", Flat(page.Find(".ac-step > div")));
        Assert.Single(page.FindAll(".ac-step[data-from-the-top] h3[data-starts][tabindex='-1']"));
        var back = Uri.EscapeDataString($"/Account/Merge?with={Nightjar24.Id}");
        Assert.Equal(new[] { "Discord", "Facebook", "Google" }.Select(way => $"/Login/{way}/Verify?returnUrl={back}"), page.FindAll(".ac-prove a").Select(way => way.GetAttribute("href")));
        Assert.Equal("account-proof", page.Find(".ac-prove button").GetAttribute("commandfor"));
        Assert.False(Offers(page, "Keep this account"));
        Assert.DoesNotContain(Mediator.Invocations, call => call.Arguments[0] is GetUserSignInProvidersQuery or GetUndoableMergeEndQuery || call.Arguments[0] is GetMixesWithScoresQuery { UserId: var asked } && asked != MyId);

        await Press(page, "Another account");
        Assert.Equal("Your other account", Cards(page)[1]);
        Assert.Empty(page.FindAll(".ac-step .piu-listrow"));
        AssertNothingOf(Nightjar24, page);
    }

    [Theory]
    [Trait("Verifies", "MERGE-004")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AnAccountThatIsPrivateOrNobodysIsNotNamedBeforeItIsProved(bool exists)
    {
        var other = exists ? Hidden.Id : Guid.NewGuid();

        var page = Merging($"?with={other}");

        Assert.Equal("Your other account", Cards(page)[1]);
        Assert.Empty(page.FindAll(".ac-step h3"));
        Assert.Equal(4, page.FindAll(".ac-prove .piu-btn").Count);
        AssertNothingOf(Hidden, page);

        await SignInWithPiugame(page, "somebody");
        Assert.Equal("That PIUGAME account isn’t connected to the other account.", Flat(page.Find(".ac-step .piu-notice")));
        AssertNothingOf(Hidden, page);
    }

    [Fact]
    [Trait("Verifies", "MERGE-004")]
    [Trait("Verifies", "MERGE-006")]
    public async Task PiugameProvesTheAccountOneOfItsPartsOpensAndNoOther()
    {
        Answer<GetUserByExternalLoginQuery, User?>(query => query is { ExternalId: "mbid:njar", LoginProviderName: "PiuGame" } ? Hidden : null);
        var page = Merging($"?with={Hidden.Id}");
        Assert.Equal(("Sign in with PIUGAME", "Sign in"), (page.Find("#account-proof .head h2").TextContent, Flat(page.Find("[data-do=piugame]"))));

        await SignInWithPiugame(page, "wrong");
        Assert.False(Proofs.HasProof(MyId, Hidden.Id));
        Assert.Equal(new PiuLogin(), page.FindComponent<LoginFields>().Instance.Value);

        await SignInWithPiugame(page, "Njar");

        Assert.True(Proofs.HasProof(MyId, Hidden.Id));
        Assert.Empty(page.FindAll(".ac-step .piu-notice"));
        Assert.Contains("SECRET The other one Opened by Google, PIUGAME", Cards(page)[1]);
    }

    [Theory]
    [Trait("Verifies", "MERGE-004")]
    [InlineData("Discord", "That Discord account isn’t connected to NJAR #0024.")]
    [InlineData("google", "That Google account isn’t connected to NJAR #0024.")]
    [InlineData("<script>", null)]
    public void ComingBackFromAProviderThatDidNotProveItSaysSoOnce(string provider, string? said)
    {
        Services.GetRequiredService<LeftForThePlayer>().Leave(MyId, new SignInTriedAsProof(provider));

        Assert.Equal(said, Merging($"?with={Nightjar24.Id}").FindAll(".ac-step .piu-notice").Select(Flat).FirstOrDefault());
        Assert.Empty(Merging($"?with={Nightjar24.Id}").FindAll(".ac-step .piu-notice"));
    }

    [Fact]
    [Trait("Verifies", "MERGE-007")]
    public void OnceProvedBothStandThereWithEveryMixAndTheOneWithMoreRecordsCarriesMostHistory()
    {
        var page = MergingProved(Nightjar24);

        Assert.Equal(new[] { "Phoenix 2: 2,314", "Phoenix: 1,876", "XX: 0", "Oldest: 17 Feb 2023 UTC", "Newest: 22 Dec 2026 UTC", "Total Rating: 98,410" }, Facts(page, 0));
        Assert.Equal(new[] { "Phoenix 2: 0", "Phoenix: 3,312", "XX: 1,040", "Oldest: 3 Aug 2019 UTC", "Newest: 11 May 2025 UTC", "Total Rating: 12,204" }, Facts(page, 1));
        Assert.StartsWith("NIGHTJAR #0001 This account Opened by Discord, PIUGAME", Cards(page)[0]);
        Assert.StartsWith("NJAR #0024 The other one Opened by Google", Cards(page)[1]);
        Assert.Equal(new[] { false, true }, Cards(page).Select(card => card.Contains("Most history")));
        Assert.All(Cards(page), card => Assert.EndsWith("Keep this account", card));
        Assert.Equal("Keep the one with the scores you want. You type a name before anything happens.", Flat(page.Find(".ac-step")));
    }

    [Fact]
    [Trait("Verifies", "MERGE-007")]
    public void EquallyMuchHistoryIsNobodysAndNoRecordsAreADash()
    {
        _holdings[MyId] = _holdings[Haneul.Id];

        var page = MergingProved(Haneul);

        Assert.All(Cards(page), card => Assert.DoesNotContain("Most history", card));
        Assert.Equal(new[] { "Oldest: –", "Newest: –", "Total Rating: 0" }, Facts(page, 1));
    }

    [Fact]
    [Trait("Verifies", "MERGE-008")]
    public async Task KeepingThisAccountShowsBothAsTheyWillBeAndWhatMovesAndWhatGoes()
    {
        var page = MergingProved(Nightjar24);
        await Press(page, "Keep this account");

        Assert.Equal("Your two accounts, afterwards", Heading(page));
        Assert.Equal(new[] { "keep", "go" }, Fates(page));
        Assert.StartsWith("NIGHTJAR #0001 You keep this one Opened by Discord, Google, PIUGAME", Cards(page)[0]);
        Assert.StartsWith("NJAR #0024 This account will be deleted Opened by nothing", Cards(page)[1]);
        Assert.EndsWith($"Hidden at once, and deleted on {PurgeDay} with everything still in it.", Cards(page)[1]);
        Assert.Equal(new[] { "Moves to NIGHTJAR #0001", "Google", "Community tools it made", "Its place on the official boards" }, List(page, 0));
        Assert.Equal(new[] { "Goes with NJAR #0024", "Its scores: 3,312 on Phoenix and 1,040 on XX", "Its play history, ratings, titles and lists", "Its communities" }, List(page, 1));
        Assert.Empty(page.FindAll(".ac-step .piu-notice"));
        Assert.Equal("Type NJAR #0024 to confirm", Flat(page.Find(".ac-step .piu-field label")));
        Assert.False(Offers(page, "Keep this account"));

        await Press(page, "Cancel");
        Assert.Equal(new string?[] { null, null }, Fates(page));
        Assert.Equal("Your two accounts", Heading(page));
        Assert.Empty(_sent);
    }

    [Theory]
    [Trait("Verifies", "MERGE-008")]
    [InlineData("NJAR #0024", true)]
    [InlineData("  njar #0024 ", true)]
    [InlineData("NJAR24", false)]
    [InlineData("NIGHTJAR #0001", false)]
    [InlineData("", false)]
    public async Task OnlyTheNameOfTheAccountThatGoesTurnsTheLastButtonOn(string typed, bool isOn)
    {
        var page = MergingProved(Nightjar24);
        await Press(page, "Keep this account");

        await Confirm(page, typed);
        Assert.Equal(isOn, !Button(page, "Merge Accounts").HasAttribute("disabled"));
        Assert.True(Button(page, "Merge Accounts").HasAttribute("data-for-good"));
        await page.InvokeAsync(() => page.FindComponents<Button>().Single(button => Flat(button.Find(".piu-btn")) == "Merge Accounts").Instance.OnClick.InvokeAsync());

        Assert.Equal(isOn ? new object[] { new ExecuteAccountMergeCommand(MyId, Nightjar24.Id) } : [], _sent);
    }

    [Fact]
    [Trait("Verifies", "MERGE-012")]
    [Trait("Verifies", "MERGE-014")]
    public async Task KeepingThisAccountEndsOnTheMergeWithWhatAnUndoGivesBack()
    {
        var page = MergingProved(Nightjar24);
        await Press(page, "Keep this account");
        await Confirm(page, "NJAR #0024");
        await Press(page, "Merge Accounts");

        Assert.Equal(("Your merge", "Accounts merged"), (page.Find("dialog .head h2").TextContent, Corner(page)));
        Assert.Equal(new[] { "keep", "go" }, Fates(page));
        Assert.StartsWith("NIGHTJAR #0001 The one you kept Opened by Discord, Google, PIUGAME", Cards(page)[0]);
        Assert.Equal("Discord, Google, PIUGAME", page.Find("[data-row=signin] .note").TextContent.Trim());
        Assert.Empty(page.FindAll(".ac-notices"));
        Assert.EndsWith("/Account/Merge?with=" + Nightjar24.Id, Nav.Uri);
    }

    [Fact]
    [Trait("Verifies", "MERGE-011")]
    [Trait("Verifies", "MERGE-012")]
    public async Task KeepingTheOtherAccountSaysItSignsYouOutAndLeavesItsNameForTheSignInPage()
    {
        var page = MergingProved(Nightjar24, "&returnUrl=%2FSetup");
        await Press(page, "Keep this account", 1);
        Assert.Equal(new[] { "go", "keep" }, Fates(page));
        Assert.Equal("You’re signed in to NIGHTJAR #0001, so you’re signed out. Sign in again to go on as NJAR #0024.", Flat(page.Find(".ac-step .piu-notice")));
        Assert.Equal(new[] { "Moves to NJAR #0024", "Discord and PIUGAME", "Community tools it made", "Its place on the official boards" }, List(page, 0));
        await Confirm(page, "nightjar #0001");
        await Press(page, "Merge Accounts");

        Assert.Equal(new object[] { new ExecuteAccountMergeCommand(Nightjar24.Id, MyId) }, _sent);
        Assert.EndsWith("/Logout/Merged", Nav.Uri);
        Assert.True(Nav.History.First().Options.ForceLoad);
        Assert.Equal(new AccountKeptInstead("NJAR #0024"), Services.GetRequiredService<LeftForThePlayer>().Take<AccountKeptInstead>(MyId));
    }

    [Theory]
    [Trait("Verifies", "MERGE-012")]
    [InlineData("/Setup?from=PiuGame&returnUrl=%2FCommunityTools", true)]
    [InlineData("/UploadPhoenixScores", true)]
    [InlineData("https://elsewhere.example/", false)]
    [InlineData("//elsewhere.example/", false)]
    [InlineData("/\\elsewhere.example/", false)]
    [InlineData("javascript:alert(1)", false)]
    public async Task AMergeComesBackToThePageThatOpenedItAndToNoOtherSite(string from, bool isOurs)
    {
        var page = Merging($"?with={Nightjar24.Id}&returnUrl={Uri.EscapeDataString(from)}");
        var back = Uri.EscapeDataString($"/Account/Merge?with={Nightjar24.Id}{(isOurs ? $"&returnUrl={Uri.EscapeDataString(from)}" : "")}");
        Assert.Equal($"/Login/Google/Verify?returnUrl={back}", page.FindAll(".ac-prove a").Last().GetAttribute("href"));

        page = MergingProved(Nightjar24, $"&returnUrl={Uri.EscapeDataString(from)}");
        await Press(page, "Keep this account");
        await Confirm(page, "NJAR #0024");
        await Press(page, "Merge Accounts");

        Assert.Equal(isOurs, Nav.History.First() is { Uri: var uri, Options.ForceLoad: true } && uri == from);
        if (!isOurs) Assert.Equal("Your merge", page.Find("dialog .head h2").TextContent);
    }

    [Fact]
    [Trait("Verifies", "MERGE-009")]
    public void AnAccountOfAnEarlierMergeIsSaidRightAfterTheProofWithItsDay()
    {
        _held[Nightjar24.Id] = On(2027, 1, 8);

        var page = MergingProved(Nightjar24);

        Assert.Equal("These two can’t be merged yet NJAR #0024 is part of an earlier merge that can still be undone, until 8 January 2027. Nothing has changed on either account.", Flat(page.Find(".ac-pane .piu-notice")));
        Assert.False(Offers(page, "Keep this account"));
        Assert.True(Offers(page, "Back to Ways to sign in"));
    }

    [Fact]
    [Trait("Verifies", "MERGE-009")]
    public void MyOwnEarlierMergeIsSaidWhenAThirdAccountIsProved()
    {
        MergedInto(MyId, Haneul.Id, "Discord");
        _held[MyId] = On(2027, 1, 19);

        var page = MergingProved(Nightjar24);

        Assert.Equal("Merge another account", page.Find("dialog .head h2").TextContent);
        Assert.Contains("NIGHTJAR #0001 is part of an earlier merge that can still be undone, until 19 January 2027. Nothing has changed on either account.", Flat(page.Find(".ac-pane .piu-notice")));
        Assert.False(Offers(page, "Keep this account"));
    }

    [Fact]
    [Trait("Verifies", "MERGE-009")]
    public async Task AMergeTheServerRefusesLeavesBothAndSaysWhy()
    {
        var page = MergingProved(Nightjar24);
        await Press(page, "Keep this account");
        await Confirm(page, "NJAR #0024");
        (_refusal, _held[Nightjar24.Id]) = (new InvalidAccountMergeException("One of the accounts is already inside a merge grace window."), On(2027, 1, 8));

        await Press(page, "Merge Accounts");

        Assert.Contains("until 8 January 2027", Flat(page.Find(".ac-pane .piu-notice")));
        Assert.Equal("Nothing changed", Corner(page));
        Assert.Equal(new string?[] { null, null }, Fates(page));
        Assert.DoesNotContain("grace window", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "MERGE-008")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task AMergeThatBreaksIsSaidAndCanBeTriedAgain()
    {
        var page = MergingProved(Nightjar24);
        await Press(page, "Keep this account");
        await Confirm(page, "NJAR #0024");
        _refusal = new InvalidOperationException("the database");

        await Press(page, "Merge Accounts");
        Assert.Contains(JSInterop.Invocations, call => call.Identifier == "PIU.toast" && $"{call.Arguments[1]}".Contains("That didn’t work."));
        Assert.Equal(new[] { "keep", "go" }, Fates(page));

        _refusal = null;
        await Press(page, "Merge Accounts");
        Assert.Equal("Your merge", page.Find("dialog .head h2").TextContent);
    }

    [Fact]
    [Trait("Verifies", "MERGE-004")]
    public async Task WhatIsShownOfThePrivateOneGoesWithTheProof()
    {
        var page = MergingProved(Hidden);
        await Press(page, "Keep this account");
        await Confirm(page, "SECRET");
        await page.InvokeAsync(() => Clock.Turn(TimeSpan.FromSeconds(5)));
        Assert.Contains("SECRET", page.Markup);

        ((MemoryCache)Services.GetRequiredService<IMemoryCache>()).Clear();
        await page.InvokeAsync(() => Clock.Turn(TimeSpan.FromSeconds(5)));

        AssertNothingOf(Hidden, page);
        Assert.Equal("Your other account", Cards(page)[1]);
        Assert.Equal(4, page.FindAll(".ac-prove .piu-btn").Count);
    }

    [Theory]
    [Trait("Verifies", "MERGE-004")]
    [InlineData("Keep this account")]
    [InlineData("Merge Accounts")]
    public async Task APressAfterTheProofHasLapsedMergesNothing(string pressed)
    {
        var page = MergingProved(Nightjar24);
        if (pressed == "Merge Accounts")
        {
            await Press(page, "Keep this account");
            await Confirm(page, "NJAR #0024");
        }

        ((MemoryCache)Services.GetRequiredService<IMemoryCache>()).Clear();
        await Press(page, pressed);

        Assert.Empty(_sent);
        Assert.Contains("Show that NJAR #0024 is yours", page.Find(".ac-step").TextContent);
        Assert.DoesNotContain("3,312", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "MERGE-008")]
    public async Task AButtonOnlyMergesWhatItSaidAndOnlyOnce()
    {
        var page = MergingProved(Nightjar24);
        await Press(page, "Keep this account");
        await Confirm(page, "NJAR #0024");
        var said = page.FindComponents<Button>().Single(button => Flat(button.Find(".piu-btn")) == "Merge Accounts").Instance.OnClick;
        await Press(page, "Cancel");
        await Press(page, "Keep this account", 1);
        await Confirm(page, "NIGHTJAR #0001");
        await page.InvokeAsync(() => said.InvokeAsync());
        Assert.Empty(_sent);

        var held = new TaskCompletionSource<AccountMergeRecord>();
        Mediator.Setup(m => m.Send(It.IsAny<ExecuteAccountMergeCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest<AccountMergeRecord> command, CancellationToken _) => _sent.Add(command)).Returns(held.Task);
        said = page.FindComponents<Button>().Single(button => Flat(button.Find(".piu-btn")) == "Merge Accounts").Instance.OnClick;
        var first = page.InvokeAsync(() => said.InvokeAsync());
        await page.InvokeAsync(() => said.InvokeAsync());
        Assert.True(Button(page, "Cancel").HasAttribute("disabled"));
        await page.InvokeAsync(() => held.SetResult(new AccountMergeRecord(Guid.NewGuid(), Nightjar24.Id, MyId, default, default)));
        await first;

        Assert.Equal(new object[] { new ExecuteAccountMergeCommand(Nightjar24.Id, MyId) }, _sent);
    }

    [Fact]
    [Trait("Verifies", "MERGE-014")]
    public async Task AMergeThatCanBeUndoneStandsOnTopAndOpensWithWhatAnUndoGivesBack()
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("en-US");
        try
        {
            MergedInto(MyId, Nightjar24.Id, "Google", "PiuGame", "PiuGame");
            var page = Open("/Account?open=theme");
            Assert.Equal("Merged account data is deleted on 1/19/2027. Until then NJAR #0024 can be brought back. Undo Merge", Flat(page.Find(".ac-notices .piu-notice")));

            await page.Find(".ac-notices button").ClickAsync(new MouseEventArgs());

            Assert.Empty(page.FindAll(".ac-notices"));
            Assert.Equal(("Your merge", "Your merge of 20 December"), (page.Find("dialog .head h2").TextContent, Heading(page)));
            Assert.Equal("NJAR #0024 is hidden, and deleted on 19 January 2027. Until then you can bring it back.", Flat(page.Find(".ac-lede")));
            Assert.StartsWith("NJAR #0024 The other one Opened by nothing", Cards(page)[1]);
            Assert.EndsWith("Hidden. Deleted on 19 January 2027.", Cards(page)[1]);
            Assert.Equal(new[]
            {
                "Google and PIUGAME open NJAR #0024 again, and no longer this account.", "NJAR #0024 is back as it was: 4,352 scores, its game tag, and public if it was.",
                "Community tools it made, and its place on the official boards, stay with this account."
            }, page.FindAll(".ac-ask li").Select(Flat));
            Assert.True(Button(page, "Undo Merge").HasAttribute("data-for-good"));

            await Press(page, "Undo Merge");
            Assert.Equal(("Merge another account", "Merge undone"), (page.Find("dialog .head h2").TextContent, Corner(page)));
            Assert.Single(_sent.OfType<UndoAccountMergeCommand>());
            Assert.Empty(page.FindAll(".ac-notices"));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    [Trait("Verifies", "MERGE-014")]
    public async Task AMergeUndoneElsewhereIsGoneAfterThePressAndNothingIsClaimed()
    {
        MergedInto(MyId, Haneul.Id, "Discord");
        var page = Open("/Account?open=merged");
        Assert.Contains("Haneul is back as it was: its game tag, and public if it was.", page.FindAll(".ac-ask li").Select(Flat));
        Merges.Clear();
        _refusal = new InvalidAccountMergeException("Only a merge inside its grace window can be undone.");

        await Press(page, "Undo Merge");

        Assert.Equal(("Merge another account", "Nothing changed"), (page.Find("dialog .head h2").TextContent, Corner(page)));
        Assert.DoesNotContain("grace window", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "MERGE-014")]
    public void TheAccountThatWasNotKeptReadsTheDayAndCannotUndo()
    {
        MergedInto(Nightjar24.Id, MyId, "Discord");

        var page = Open("/Account?open=signin");

        Assert.StartsWith("Merged account data is deleted on", Flat(page.Find(".ac-notices .piu-notice")));
        Assert.Empty(page.FindAll(".ac-notices button"));
        Assert.Contains("Two accounts already?", page.Find(".ac-pane").TextContent);
        AssertNothingOf(Nightjar24, page);
    }

    [Theory]
    [Trait("Verifies", "MERGE-014")]
    [Trait("Verifies", "ACCOUNT-020")]
    [InlineData("")]
    [InlineData("?with=the retired one")]
    public void MergingOpensTheMergeThatStandsAndOneWithoutAMergeOpensMerging(string query)
    {
        Assert.Equal("Merge another account", Open("/Account?open=merged").Find("dialog .head h2").TextContent);
        MergedInto(MyId, Nightjar24.Id, "Google");

        Assert.Equal("Your merge", Merging(query.Replace("the retired one", $"{Nightjar24.Id}")).Find("dialog .head h2").TextContent);
        var page = Open("/Account?open=signin");
        Assert.Contains("You merged NJAR #0024 into this one", Flat(page.Find(".ac-pane > .ac-line")));
        Assert.Contains("It can be undone until 19 January 2027. See your merge", Flat(page.Find(".ac-pane > .ac-line")));
    }

    [Theory]
    [Trait("Verifies", "MERGE-002")]
    [InlineData("?with=me")]
    [InlineData("?with=nonsense")]
    public void AnAddressThatNamesNobodyElseStartsWithThePick(string query)
    {
        Assert.NotNull(Merging(query.Replace("me", $"{MyId}")).Find("input[type=search]"));
    }

    private sealed record Holding(string[] Logins, Dictionary<MixEnum, int> Kept, RecordDates? Dates, int Rating);
}
