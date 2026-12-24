using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Moq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services.Search;
using Xunit;

namespace ScoreTracker.Tests.Components.Search;

public sealed class SearchPeopleTests
{
    private static readonly Guid Roxy = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Hidden = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly PlayerVisibility Mate = new(true, false, false, false, new[] { Name.From("Example Crew") });

    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new();

    public SearchPeopleTests()
    {
        _currentUser.Setup(c => c.IsLoggedIn).Returns(true);
        GivenPlayers();
        GivenBoardPlayers();
        _mediator.Setup(m => m.Send(It.IsAny<GetPlayersVisibilityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PlayerVisibility>());
        _mediator.Setup(m => m.Send(It.IsAny<GetCountryImagesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Name, Uri> { ["Brazil"] = new("https://piu.test/brazil.png") });
    }

    private void GivenPlayers(params PlayerSearchHit[] players)
    {
        _mediator.Setup(m => m.Send(It.Is<SearchPlayersQuery>(q => q.Term == "ro" && q.Take == 3),
            It.IsAny<CancellationToken>())).ReturnsAsync(players);
    }

    private void GivenBoardPlayers(params OfficialPlayerRecord[] players)
    {
        _mediator.Setup(m => m.Send(It.Is<SearchOfficialBoardTagsQuery>(q => q.Term == "ro" && q.Mix == MixEnum.Phoenix2),
            It.IsAny<CancellationToken>())).ReturnsAsync(players);
    }

    private static PlayerSearchHit Player(string name, PlayerVisibility visibility, Guid? id = null, string? tag = null,
        string? country = null)
    {
        return new PlayerSearchHit(id ?? Guid.NewGuid(), name, tag == null ? (Name?)null : Name.From(tag),
            new Uri($"https://piu.test/{name}.png"), country == null ? (Name?)null : Name.From(country), visibility);
    }

    private Task<IReadOnlyList<SearchPerson>> Find()
    {
        return new SearchPeople(_mediator.Object, _currentUser.Object).Named("ro", MixEnum.Phoenix2,
            CancellationToken.None);
    }

    [Fact]
    public async Task PlayersOfTheSiteComeFirstThenBoardPlayersThreeInAll()
    {
        GivenPlayers(Player("Roxy", Mate, Roxy, "ROXY#4471", "Brazil"), Player("Robby", PlayerVisibility.PublicOnly));
        GivenBoardPlayers(new OfficialPlayerRecord(1, "ROCKET#0212", null, null),
            new OfficialPlayerRecord(2, "PROTO#1180", new Uri("https://piu.test/proto.png"), null));

        var people = await Find();

        Assert.Equal(new[]
        {
            new SearchPerson("Roxy", "#4471", "https://piu.test/Roxy.png", "Brazil", "https://piu.test/brazil.png",
                $"/Player/{Roxy}", "community"),
            people[1],
            new SearchPerson("ROCKET", "#0212",
                "https://piuimages.arroweclip.se/avatars/4f617606e7751b2dc2559d80f09c40bf.png", null, null,
                "/OfficialLeaderboards/Players?player=ROCKET%230212", null)
        }, people);
        Assert.Equal(("Robby", null, null, null, null),
            (people[1].Name, people[1].Tag, people[1].Country, people[1].Flag, people[1].Mark));
    }

    [Fact]
    public async Task ABoardTagOfAListedPlayerSharesTheirRow()
    {
        GivenPlayers(Player("Roxy", Mate, Roxy));
        GivenBoardPlayers(new OfficialPlayerRecord(1, "ROXY#4471", null, Roxy));

        var roxy = Assert.Single(await Find());

        Assert.Equal(("Roxy", "#4471", $"/Player/{Roxy}"), (roxy.Name, roxy.Tag, roxy.To));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task ABoardTagOfSomebodyTheViewerMayNotSeeLooksLikeAnyOther()
    {
        GivenBoardPlayers(new OfficialPlayerRecord(1, "ROCKET#0212", null, Hidden));
        _mediator.Setup(m => m.Send(It.IsAny<GetPlayersVisibilityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PlayerVisibility> { [Hidden] = PlayerVisibility.Hidden });
        var linked = Assert.Single(await Find());

        GivenBoardPlayers(new OfficialPlayerRecord(1, "ROCKET#0212", null, null));
        Assert.Equal(Assert.Single(await Find()), linked);
    }

    [Theory]
    [InlineData(true, true, "you")]
    [InlineData(false, true, "rival")]
    [InlineData(false, false, "community")]
    public async Task APersonCarriesTheFirstMarkThatFits(bool isYou, bool isRival, string mark)
    {
        var visibility = Mate with { IsYou = isYou, IsYourRival = isRival };
        GivenPlayers(Player("Roxy", visibility));
        GivenBoardPlayers(new OfficialPlayerRecord(1, "ROXANNE#0001", null, Roxy));
        _mediator.Setup(m => m.Send(It.Is<GetPlayersVisibilityQuery>(q => q.UserIds.Single() == Roxy),
            It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, PlayerVisibility> { [Roxy] = visibility });

        Assert.Equal(new[] { mark, mark }, (await Find()).Select(p => p.Mark));
    }

    [Fact]
    public async Task ThePlayersAndTheBoardAreAskedAtOnce()
    {
        var board = new TaskCompletionSource<IReadOnlyList<OfficialPlayerRecord>>();
        _mediator.Setup(m => m.Send(It.IsAny<SearchPlayersQuery>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                await board.Task;
                return Array.Empty<PlayerSearchHit>();
            });
        _mediator.Setup(m => m.Send(It.IsAny<SearchOfficialBoardTagsQuery>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                board.SetResult(Array.Empty<OfficialPlayerRecord>());
                return board.Task;
            });

        Assert.Empty(await Find().WaitAsync(TimeSpan.FromSeconds(10)));
    }
}
