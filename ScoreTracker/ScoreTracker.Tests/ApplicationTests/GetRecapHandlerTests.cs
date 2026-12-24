using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetRecapHandlerTests
{
    private static readonly Guid PlayerOne = Guid.NewGuid();
    private static readonly RecapDeck Deck = new(Array.Empty<PlainFacts>())
    {
        Cover = new CoverSlide(new[] { MixEnum.Phoenix2, MixEnum.Phoenix }, false)
    };

    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IRecapRepository> _recaps = new();
    private readonly Mock<IUserReader> _users = new();

    public GetRecapHandlerTests()
    {
        _recaps.Setup(r => r.GetDeck("2026", PlayerOne, It.IsAny<CancellationToken>())).ReturnsAsync(Deck);
    }

    private void GivenPlayerOne(bool isPublic, string name = "PLAYERONE")
    {
        _users.Setup(u => u.GetUser(PlayerOne, It.IsAny<CancellationToken>())).ReturnsAsync(new UserBuilder()
            .WithId(PlayerOne).WithName(name).WithIsPublic(isPublic)
            .WithProfileImage(new Uri("https://example.com/one.png")).Build());
    }

    private void SignedInAs(Guid userId)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new UserBuilder().WithId(userId).Build());
    }

    private Task<SeenRecap?> Open(string edition = "2026")
    {
        return new GetRecapHandler(_users.Object, _currentUser.Object, _recaps.Object)
            .Handle(new GetRecapQuery(edition, PlayerOne), CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task APublicPlayersRecapOpensForAVisitorWhoIsNotSignedIn()
    {
        GivenPlayerOne(isPublic: true);

        var recap = await Open();

        Assert.NotNull(recap);
        Assert.Same(Deck, recap.Deck);
        Assert.False(recap.IsYours);
        Assert.Equal(new RecapPerson(PlayerOne, "PLAYERONE", new Uri("https://example.com/one.png")),
            recap.People[recap.PlayerId]);
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task APrivatePlayersRecapOpensForThemselfSignedIn()
    {
        GivenPlayerOne(isPublic: false);
        SignedInAs(PlayerOne);

        var recap = await Open();

        Assert.NotNull(recap);
        Assert.True(recap.IsYours);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "DECK-013")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task APrivatePlayersRecapOpensForNobodyElse(bool isSignedIn)
    {
        GivenPlayerOne(isPublic: false);
        if (isSignedIn) SignedInAs(Guid.NewGuid());

        Assert.Null(await Open());
        _recaps.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    public async Task NoSuchAccountAnswersLikeAPrivateOne()
    {
        Assert.Null(await Open());
        _recaps.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    public async Task APlayerWithoutARecapIsStillKnownToWhoOpensIt()
    {
        GivenPlayerOne(isPublic: true);

        var recap = await Open("winter-2027");

        Assert.NotNull(recap);
        Assert.Null(recap.Deck);
        Assert.Equal("PLAYERONE", recap.People[PlayerOne].Name);
    }

    [Theory]
    [InlineData("PLAYERONE #1234", "PLAYERONE")]
    [InlineData("PLAYERONE#1234", "PLAYERONE")]
    [InlineData("TRACK #12", "TRACK #12")]
    [InlineData("#1234", "#1234")]
    [Trait("Verifies", "DECK-015")]
    public async Task ANameGoesWithoutTheNumberOfItsGameTag(string name, string shown)
    {
        GivenPlayerOne(isPublic: true, name);

        Assert.Equal(shown, (await Open())!.People[PlayerOne].Name);
    }
}
