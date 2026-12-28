using ScoreTracker.Components;
using System.Reflection;
using Bunit;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using ScoreTracker.Application.Queries;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Data.Clients;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.Recaps.Parts;
using ScoreTracker.Web.Components.Recaps.Year2026;
using ScoreTracker.Web.Components.Recaps.Year2026.Cards;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Security;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapInAPictureTests : RecapTestBase
{
    private static readonly TypeSlide CoolHead = AType(PlayerType2026.CoolHead, new BadgeProof.BestTwoOutOfThree(12, 40, .3));
    private static readonly WhatHappened Rebuild = new WhatHappened.TheRebuild(61, 0, Array.Empty<SoFar>());
    private static readonly Proof OnFridays = new BadgeProof.CantItsThursday([new SetDay(9, 11, DayOfWeek.Friday)]);

    private IStringLocalizer<App> Texts => Services.GetRequiredService<IStringLocalizer<App>>();

    private static RecapDeck DeckWithACard(TypeSlide? type, params Proof[] proofs)
    {
        return DeckOf() with { Year = AYear(Rebuild), Type = type, Card = new CardSlide(proofs) };
    }

    private RecapShareCard InAPicture(TypeSlide? type, params Proof[] proofs)
    {
        return CardInAPicture.Of(Opened(DeckWithACard(type, proofs), charts: LogIn), Texts, GlowingCharts.Only(LogIn.Id, BubbleGlow.Rare))!;
    }

    private async Task<(IActionResult Answer, RecapShareCard? Drawn, string CacheControl)> AskForThePictureOf(SeenRecap? seen)
    {
        RecapShareCard? drawn = null;
        Mediator.Setup(m => m.Send(new GetRecapQuery("2026", PlayerOne), It.IsAny<CancellationToken>())).ReturnsAsync(seen);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { LogIn });
        Mediator.Setup(m => m.Send(It.IsAny<GetRecapShareCardQuery>(), It.IsAny<CancellationToken>()))
            .Callback((object asked, CancellationToken _) => drawn = ((GetRecapShareCardQuery)asked).Card).ReturnsAsync(new byte[] { 1 });
        var controller = new RecapPictureController(Mediator.Object, new FeatureGate(Toggles, CurrentUser.Object), Texts, Services.GetRequiredService<DifficultyGlow>())
            { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        return (await controller.Card(PlayerOne, "2026", CancellationToken.None), drawn, controller.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    [Trait("Verifies", "DECK-026")]
    public void ItHoldsTheNameWhatTheCardLeadsWithAndTwoLinesThatBackItUp()
    {
        var card = InAPicture(CoolHead, new PlainProof.PlaceInTheWorld(1, LogIn.Id), new PlainProof.PerfectGames(3));

        Assert.Equal(("PLAYERONE", "Cool Head", false), (card.Name, card.Label, card.IsOnTheStage));
        Assert.Equal(("The Rebuild", "Went back for the old charts.", false), (card.First!.Name, card.First.Line, card.First.IsInGold));
        Assert.Equal(("1st in the world", "Log In S20.", true), (card.Second!.Name, card.Second.Line, card.Second.IsInGold));
        Assert.Contains("rc-mk-globe", card.Second.Sign!.Art);
    }

    [Fact]
    [Trait("Verifies", "DECK-026")]
    public void LedByAKindOfYearTwoProofsBackItUpEachWithItsOwnPicture()
    {
        var card = InAPicture(null, new PlainProof.HardestPass(LogIn.Id, 971_204), new BadgeProof.FeetFirst(24, 21), new PlainProof.PerfectGames(3));

        Assert.Equal("The Rebuild", card.Label);
        Assert.Equal(("Hardest pass", "Log In S20, 971,204."), (card.First!.Name, card.First.Line));
        Assert.EndsWith("s20.png", card.First.Ball!.Url);
        Assert.Equal(("Feet First", "https://piuimages.arroweclip.se/small/songs/STEP.webp"), (card.Second!.Name, card.Second.Badge!.Song.Url));
        Assert.Equal("3", InAPicture(null, new PlainProof.PerfectGames(3)).First!.Number);
    }

    [Fact]
    [Trait("Verifies", "DECK-026")]
    public async Task EveryOneOfOurSignsCanBeDrawn()
    {
        var renderer = new SkiaShareCardRenderer();
        var everySign = SignArt.Types.Values.Concat(SignArt.KindsOfYear.Values).Concat(SignArt.Achievements.Values)
            .Append(DoorSigns.All[typeof(MoreDoor.WorldFamous)]).Select(CardInAPicture.Drawn).ToArray();
        var pictures = new HashSet<string>();
        foreach (var two in everySign.Chunk(2))
        {
            var card = InAPicture(null) with
            {
                First = new RecapShareCard.Row("A", "B") { Sign = two[0] }, Second = new RecapShareCard.Row("A", "B") { Sign = two[^1] }
            };
            pictures.Add(Convert.ToBase64String(await renderer.RenderRecapCard(card)));
        }

        Assert.Equal((everySign.Length + 1) / 2, pictures.Count);
    }

    [Theory]
    [InlineData(FeatureState.Dark, true, false)]
    [InlineData(FeatureState.SemiDark, false, false)]
    [InlineData(FeatureState.SemiDark, true, true)]
    [InlineData(FeatureState.Live, false, true)]
    [Trait("Verifies", "DECK-026")]
    [Trait("Verifies", "TOGGLE-002")]
    public async Task ItsAddressAnswersWhoeverTheRecapIsOnFor(FeatureState state, bool isTheOwner, bool isThere)
    {
        Toggles.Set(FeatureToggle.Recap2026, state);
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(isTheOwner);
        if (isTheOwner) CurrentUser.SetupGet(c => c.User).Returns(Owner);

        var (answer, drawn, cacheControl) = await AskForThePictureOf(SeenBy(DeckWithACard(CoolHead), false));

        Assert.Equal((isThere, isThere ? "no-store" : string.Empty), (drawn != null, cacheControl));
        if (isThere) Assert.Equal("image/png", Assert.IsType<FileContentResult>(answer).ContentType);
        else Assert.IsType<NotFoundResult>(answer);
    }

    [Fact]
    [Trait("Verifies", "DECK-026")]
    public async Task WhereTheRecapOpensForNobodyOrThereIsNoneThereIsNoPicture()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);

        Assert.IsType<NotFoundResult>((await AskForThePictureOf(null)).Answer);
        Assert.IsType<NotFoundResult>((await AskForThePictureOf(new SeenRecap(PlayerOne, true,
            new Dictionary<Guid, RecapPerson> { [PlayerOne] = new(PlayerOne, "PLAYERONE", null) }, null) { InItsPlace = new InPlaceOfARecap.OnItsWay() })).Answer);
    }

    [Fact]
    [Trait("Verifies", "DECK-026")]
    public async Task ThePlayersOwnShowsWhatAStrangerWouldSee()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);

        var (_, drawn, _) = await AskForThePictureOf(SeenBy(DeckWithACard(null, OnFridays, new PlainProof.PerfectGames(3)), true) with { IsPrivate = true });

        Assert.Equal(("Perfect Games", (RecapShareCard.Row?)null), (drawn!.First!.Name, drawn.Second));
    }

    [Fact]
    public void WhoeverAsksForThousandsIsTurnedAway()
    {
        Assert.Equal(SearchLimit.PolicyName, typeof(RecapPictureController).GetMethod(nameof(RecapPictureController.Card))!
            .GetCustomAttribute<EnableRateLimitingAttribute>()!.PolicyName);
    }

    [Theory]
    [InlineData("en-US", "PLAYERONE’s 2026", "PLAYERONE, 2026: Cool Head")]
    [InlineData("fr-FR", "PLAYERONE en 2026", null)]
    [Trait("Verifies", "DECK-026")]
    public void APublicPlayersPageCarriesThePictureInItsPreviewTags(string language, string title, string? alt)
    {
        In(language);
        var site = $"https://piuscores.arroweclip.se/Player/{PlayerOne}/Recap/2026";

        var tags = RenderComponent<PreviewTags>(p => p.Add(c => c.Recap, Seen(DeckWithACard(CoolHead), false))).FindAll("meta")
            .ToDictionary(tag => tag.GetAttribute("property") ?? tag.GetAttribute("name")!, tag => tag.GetAttribute("content"));

        Assert.Equal((title, site, $"{site}/Card.png?culture={language}", "summary_large_image"),
            (tags["og:title"], tags["og:url"], tags["og:image"], tags["twitter:card"]));
        if (alt != null) Assert.Equal(alt, tags["og:image:alt"]);
    }

    [Fact]
    [Trait("Verifies", "DECK-026")]
    public void APrivatePlayersPageAndOneWithoutARecapCarryNoPreviewTags()
    {
        var hidden = Seen(SeenBy(DeckWithACard(CoolHead), true) with { IsPrivate = true });

        Assert.Empty(RenderComponent<PreviewTags>(p => p.Add(c => c.Recap, hidden)).Markup.Trim());
        Assert.Empty(RenderComponent<PreviewTags>(p => p.Add(c => c.Recap, Without(new InPlaceOfARecap.SatThisOneOut()))).Markup.Trim());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "DECK-025")]
    public void ThePrivatePlayersButtonHasNoAddressAndWaitsUntilThereIsAShareSheet(bool isPrivate)
    {
        var button = RenderComponent<Deck>(p => p.Add(c => c.Recap, Seen(SeenBy(DeckWithACard(CoolHead), true) with { IsPrivate = isPrivate })))
            .Find(".card button.share");

        Assert.Equal((isPrivate, isPrivate ? null : $"/Player/{PlayerOne}/Recap/2026"), (button.HasAttribute("hidden"), button.GetAttribute("data-url")));
        Assert.Equal($"/Player/{PlayerOne}/Recap/2026/Card.png?culture=en-US", button.GetAttribute("data-picture"));
    }
}
