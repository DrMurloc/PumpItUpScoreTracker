using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Moq;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Randomizer.Application;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Contracts.Events;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class DrawSagaTests
{
    private readonly Mock<IDrawRepository> _draws = new();
    private readonly Mock<IRandomizerRepository> _settings = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IBotClient> _bot = new();
    private readonly Mock<IFeatureToggleReader> _toggles = new();
    private readonly User _user = new UserBuilder().Build();

    public DrawSagaTests()
    {
        TheNewRandomizerIs(true);
    }

    private DrawSaga BuildSaga()
    {
        return new DrawSaga(_draws.Object, _settings.Object, _currentUser.Object, _mediator.Object,
            _charts.Object, _bot.Object, _toggles.Object);
    }

    private void TheNewRandomizerIs(bool isOn)
    {
        _toggles.Setup(t => t.IsOnFor(FeatureToggle.Randomizer, _user)).Returns(isOn);
    }

    private void LogIn(bool asAdmin = false)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(_user);
        _currentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(asAdmin);
    }

    private void RolesAre(Guid tournamentId, params UserTournamentRole[] roles)
    {
        _mediator.Setup(m => m.Send(It.Is<GetTournamentRolesQuery>(q => q.TournamentId == tournamentId),
            It.IsAny<CancellationToken>())).ReturnsAsync(roles);
    }

    private static DrawDto Draw(Guid? tournamentId = null)
    {
        return new DrawDto(Guid.NewGuid(), Guid.NewGuid(), MixEnum.Phoenix, tournamentId,
            Array.Empty<DrawCardDto>());
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    [Trait("Verifies", "SPECTATE-006")]
    public async Task PersonalDrawIsCreatedForTheCurrentUserAndPublishesDrawUpdated()
    {
        LogIn();
        var chartIds = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var draw = Draw();
        _draws.Setup(d => d.ReplacePersonalDraw(_user.Id, MixEnum.Phoenix, chartIds, It.IsAny<CancellationToken>()))
            .ReturnsAsync(draw);

        var result = await BuildSaga()
            .Handle(new CreateDrawCommand(null, MixEnum.Phoenix, chartIds), CancellationToken.None);

        Assert.Equal(draw, result);
        _mediator.Verify(m => m.Publish(It.Is<DrawUpdatedEvent>(e => e.DrawId == draw.Id && e.Slug == draw.Slug),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TournamentDrawRequiresARoleOnTheTournament()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        RolesAre(tournamentId);

        await Assert.ThrowsAsync<NotAuthorizedException>(() => BuildSaga().Handle(
            new CreateDrawCommand(tournamentId, MixEnum.Phoenix, Array.Empty<Guid>(), "R1"),
            CancellationToken.None));

        _draws.Verify(d => d.CreateTournamentDraw(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<MixEnum>(),
            It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TournamentMatchesRequireAName()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.Assistant));

        await Assert.ThrowsAsync<RandomizerException>(() => BuildSaga().Handle(
            new CreateDrawCommand(tournamentId, MixEnum.Phoenix, new[] { Guid.NewGuid() }),
            CancellationToken.None));

        _draws.Verify(d => d.CreateTournamentDraw(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<MixEnum>(),
            It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AssistantsCreateNamedTournamentMatches()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.Assistant));
        var draw = Draw(tournamentId);
        _draws.Setup(d => d.CreateTournamentDraw(tournamentId, "R1 - Ada vs Kei", MixEnum.Phoenix2,
            It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(draw);

        var result = await BuildSaga().Handle(
            new CreateDrawCommand(tournamentId, MixEnum.Phoenix2, new[] { Guid.NewGuid() }, "R1 - Ada vs Kei"),
            CancellationToken.None);

        Assert.Equal(draw, result);
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-006")]
    public async Task RedrawRefillsTheDrawUnderItsContextAuthorization()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        var draw = Draw(tournamentId);
        var chartIds = new[] { Guid.NewGuid() };
        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.Assistant));
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);
        _draws.Setup(d => d.RedrawCards(draw.Id, MixEnum.Phoenix, chartIds, It.IsAny<CancellationToken>()))
            .ReturnsAsync(draw);

        var result = await BuildSaga()
            .Handle(new RedrawCardsCommand(draw.Id, MixEnum.Phoenix, chartIds), CancellationToken.None);

        Assert.Equal(draw, result);
        _mediator.Verify(m => m.Publish(It.Is<DrawUpdatedEvent>(e => e.DrawId == draw.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeletingAMatchRequiresARoleAndPublishes()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        var draw = Draw(tournamentId);
        RolesAre(tournamentId);
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);

        await Assert.ThrowsAsync<NotAuthorizedException>(() => BuildSaga()
            .Handle(new DeleteDrawCommand(draw.Id), CancellationToken.None));

        _draws.Verify(d => d.DeleteDraw(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AssistantsCannotDeleteTournamentMatches()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        var draw = Draw(tournamentId);
        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.Assistant));
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);

        await Assert.ThrowsAsync<NotAuthorizedException>(() => BuildSaga()
            .Handle(new DeleteDrawCommand(draw.Id), CancellationToken.None));

        _draws.Verify(d => d.DeleteDraw(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-006")]
    public async Task OrganizersDeleteMatchesAndPublish()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        var draw = Draw(tournamentId);
        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.TournamentOrganizer));
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);

        await BuildSaga().Handle(new DeleteDrawCommand(draw.Id), CancellationToken.None);

        _draws.Verify(d => d.DeleteDraw(draw.Id, It.IsAny<CancellationToken>()), Times.Once);
        _mediator.Verify(m => m.Publish(It.Is<DrawUpdatedEvent>(e => e.DrawId == draw.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-001")]
    [Trait("Verifies", "SPECTATE-006")]
    public async Task OrganizersRenameAMatchAndTheSlugNeverMoves()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        var draw = Draw(tournamentId);
        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.TournamentOrganizer));
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);

        await BuildSaga().Handle(new RenameDrawCommand(draw.Id, "  Grand Final  "), CancellationToken.None);

        _draws.Verify(d => d.RenameDraw(draw.Id, "Grand Final", It.IsAny<CancellationToken>()), Times.Once);
        _mediator.Verify(m => m.Publish(It.Is<DrawUpdatedEvent>(e => e.DrawId == draw.Id && e.Slug == draw.Slug),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AssistantsCannotRenameMatches()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        var draw = Draw(tournamentId);
        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.Assistant));
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);

        await Assert.ThrowsAsync<NotAuthorizedException>(() => BuildSaga()
            .Handle(new RenameDrawCommand(draw.Id, "Grand Final"), CancellationToken.None));

        _draws.Verify(d => d.RenameDraw(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PersonalDrawsCannotBeRenamed()
    {
        LogIn();
        var draw = Draw();
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);

        await Assert.ThrowsAsync<RandomizerException>(() => BuildSaga()
            .Handle(new RenameDrawCommand(draw.Id, "My Draw"), CancellationToken.None));
    }

    [Fact]
    public async Task RenamingToABlankNameIsRejected()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        var draw = Draw(tournamentId);
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);

        await Assert.ThrowsAsync<RandomizerException>(() => BuildSaga()
            .Handle(new RenameDrawCommand(draw.Id, "   "), CancellationToken.None));

        _draws.Verify(d => d.RenameDraw(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "RAND-012")]
    [Trait("Verifies", "SPECTATE-006")]
    public async Task SettingACardStateAuthorizesAgainstTheDrawsContextAndPublishes()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        var draw = Draw(tournamentId);
        var pullId = Guid.NewGuid();
        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.Assistant));
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);

        await BuildSaga().Handle(new SetDrawCardStateCommand(draw.Id, pullId, DrawCardState.Vetoed),
            CancellationToken.None);

        _draws.Verify(d => d.SetCardState(draw.Id, pullId, DrawCardState.Vetoed, It.IsAny<CancellationToken>()),
            Times.Once);
        _mediator.Verify(m => m.Publish(It.Is<DrawUpdatedEvent>(e => e.DrawId == draw.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-006")]
    public async Task ClearingVetoedCardsReturnsTheCompactedDraw()
    {
        LogIn();
        var draw = Draw();
        var compacted = draw with { Cards = Array.Empty<DrawCardDto>() };
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);
        _draws.Setup(d => d.ClearVetoed(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(compacted);

        var result = await BuildSaga().Handle(new ClearVetoedCardsCommand(draw.Id), CancellationToken.None);

        Assert.Equal(compacted, result);
        _mediator.Verify(m => m.Publish(It.IsAny<DrawUpdatedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RAND-001")]
    public async Task ActiveDrawQueryReturnsNullWhenLoggedOut()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(false);

        var result = await BuildSaga().Handle(new GetActiveDrawQuery(null), CancellationToken.None);

        Assert.Null(result);
        _draws.Verify(d => d.GetActiveDraw(It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    [Trait("Verifies", "SPECTATE-006")]
    public async Task KeepingADrawKeepsThePlayersOwnAndTellsWhoeverWatches()
    {
        LogIn();
        var (open, kept, slug) = (AnOpenDraw(), Draw(), Guid.NewGuid());
        _draws.Setup(d => d.Keep(_user.Id, open, new string('n', 100), new string('x', 250), slug,
            It.IsAny<CancellationToken>())).ReturnsAsync(kept);

        var result = await BuildSaga().Handle(new KeepDrawCommand(open, $" {new string('n', 120)} ",
            new string('x', 300), slug), CancellationToken.None);

        Assert.Equal(kept, result);
        _mediator.Verify(m => m.Publish(new DrawUpdatedEvent(kept.Id, kept.Slug), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public void ADrawIsKeptWithoutWaitingForWhoeverWatches()
    {
        LogIn();
        var open = AnOpenDraw();
        _draws.Setup(d => d.Keep(_user.Id, open, null, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(Draw());
        _mediator.Setup(m => m.Publish(It.IsAny<DrawUpdatedEvent>(), It.IsAny<CancellationToken>()))
            .Returns(new TaskCompletionSource().Task);

        Assert.True(BuildSaga().Handle(new KeepDrawCommand(open), CancellationToken.None).IsCompletedSuccessfully);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task ADrawWithoutANameHasNoneAndAVisitorKeepsNone()
    {
        var open = AnOpenDraw();
        await Assert.ThrowsAsync<UserNotLoggedInException>(() =>
            BuildSaga().Handle(new KeepDrawCommand(open), CancellationToken.None));

        LogIn();
        _draws.Setup(d => d.Keep(_user.Id, open, null, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(Draw());
        await BuildSaga().Handle(new KeepDrawCommand(open, " ", ""), CancellationToken.None);

        _draws.Verify(d => d.Keep(_user.Id, open, null, null, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RAND-006")]
    public async Task APlayerMarksTheCardsOfTheirOwnDrawAndNobodyElses()
    {
        LogIn(true);
        var (own, somebodyElses) = (Guid.NewGuid(), Guid.NewGuid());
        var slug = Guid.NewGuid();
        _draws.Setup(d => d.GetOwner(own, It.IsAny<CancellationToken>())).ReturnsAsync(new DrawOwner(slug, _user.Id, null));
        _draws.Setup(d => d.GetOwner(somebodyElses, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DrawOwner(Guid.NewGuid(), Guid.NewGuid(), null));
        var marks = new Dictionary<Guid, DrawCardState>
        {
            [Guid.NewGuid()] = DrawCardState.Cleared, [Guid.NewGuid()] = DrawCardState.None
        };

        Assert.False(await BuildSaga().Handle(new MarkCardsCommand(own, marks), CancellationToken.None));
        _draws.Setup(d => d.Mark(own, marks, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        Assert.True(await BuildSaga().Handle(new MarkCardsCommand(own, marks), CancellationToken.None));
        await Assert.ThrowsAsync<NotAuthorizedException>(() =>
            BuildSaga().Handle(new MarkCardsCommand(somebodyElses, marks), CancellationToken.None));
        await Assert.ThrowsAsync<RandomizerException>(() =>
            BuildSaga().Handle(new MarkCardsCommand(Guid.NewGuid(), marks), CancellationToken.None));

        _draws.Verify(d => d.Mark(own, marks, It.IsAny<CancellationToken>()), Times.Exactly(2));
        _draws.Verify(d => d.Mark(It.Is<Guid>(id => id != own), It.IsAny<IReadOnlyDictionary<Guid, DrawCardState>>(),
            It.IsAny<CancellationToken>()), Times.Never);
        _mediator.Verify(m => m.Publish(new DrawUpdatedEvent(own, slug), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "RAND-006")]
    [Trait("Verifies", "SPECTATE-006")]
    public void AMarkDoesNotWaitForWhoeverWatches()
    {
        LogIn();
        var (own, marks) = (Guid.NewGuid(), new Dictionary<Guid, DrawCardState> { [Guid.NewGuid()] = DrawCardState.Vetoed });
        _draws.Setup(d => d.GetOwner(own, It.IsAny<CancellationToken>())).ReturnsAsync(new DrawOwner(Guid.NewGuid(), _user.Id, null));
        _mediator.Setup(m => m.Publish(It.IsAny<DrawUpdatedEvent>(), It.IsAny<CancellationToken>()))
            .Returns(new TaskCompletionSource().Task);

        Assert.True(BuildSaga().Handle(new MarkCardsCommand(own, marks), CancellationToken.None).IsCompletedSuccessfully);
    }

    [Fact]
    [Trait("Verifies", "RAND-012")]
    [Trait("Verifies", "TDRAW-002")]
    public async Task OnlyStaffMarkTheCardsOfAMatch()
    {
        LogIn();
        var (match, tournamentId) = (Guid.NewGuid(), Guid.NewGuid());
        var marks = new Dictionary<Guid, DrawCardState> { [Guid.NewGuid()] = DrawCardState.Vetoed };
        _draws.Setup(d => d.GetOwner(match, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DrawOwner(Guid.NewGuid(), null, tournamentId));

        RolesAre(tournamentId);
        await Assert.ThrowsAsync<NotAuthorizedException>(() =>
            BuildSaga().Handle(new MarkCardsCommand(match, marks), CancellationToken.None));
        _draws.Verify(d => d.Mark(It.IsAny<Guid>(), It.IsAny<IReadOnlyDictionary<Guid, DrawCardState>>(),
            It.IsAny<CancellationToken>()), Times.Never);

        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.Assistant));
        await BuildSaga().Handle(new MarkCardsCommand(match, marks), CancellationToken.None);
        _draws.Verify(d => d.Mark(match, marks, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static OpenDraw AnOpenDraw()
    {
        return new OpenDraw(MixEnum.Phoenix2, DrawPlan.From([DrawBucket.From(1, 3, "level = S20")]), []);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-014")]
    [Trait("Verifies", "TDRAW-015")]
    public async Task PushSendsThePlayOrderCardToTheConfiguredChannel()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.Assistant));

        var district = new ChartBuilder().WithSongName("District 1").WithLevel(17).Build();
        var achluoias = new ChartBuilder().WithSongName("Achluoias").WithType(ChartType.Double).WithLevel(24).Build();
        var gargoyle = new ChartBuilder().WithSongName("Gargoyle").WithLevel(19).Build();
        var chimera = new ChartBuilder().WithSongName("Chimera").WithLevel(21).Build();
        var draw = new DrawDto(Guid.NewGuid(), Guid.NewGuid(), MixEnum.Phoenix, tournamentId, new[]
        {
            new DrawCardDto(Guid.NewGuid(), district.Id, 1, DrawCardState.None),
            new DrawCardDto(Guid.NewGuid(), achluoias.Id, 2, DrawCardState.Vetoed),
            new DrawCardDto(Guid.NewGuid(), gargoyle.Id, 3, DrawCardState.Protected),
            new DrawCardDto(Guid.NewGuid(), chimera.Id, 4, DrawCardState.Cleared)
        }, "Quarterfinals #1", WhosPlaying: "Ada vs Kei");
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);
        _mediator.Setup(m => m.Send(It.Is<GetTournamentDiscordChannelQuery>(q => q.TournamentId == tournamentId),
            It.IsAny<CancellationToken>())).ReturnsAsync((ulong?)42);
        _mediator.Setup(m => m.Send(new GetTournamentNameQuery(tournamentId), It.IsAny<CancellationToken>()))
            .ReturnsAsync("Bumble Bee Brawl");
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix, null, null, It.IsAny<IEnumerable<Guid>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(new[] { district, achluoias, gargoyle, chimera });
        RichBotMessage? sent = null;
        ulong[]? channels = null;
        _bot.Setup(b => b.SendRichMessages(It.IsAny<IEnumerable<RichBotMessage>>(), It.IsAny<IEnumerable<ulong>>(),
                It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<RichBotMessage>, IEnumerable<ulong>, CancellationToken>((messages, channelIds, _) =>
            {
                sent = messages.Single();
                channels = channelIds.ToArray();
            })
            .Returns(Task.CompletedTask);

        await BuildSaga().Handle(new PushDrawToDiscordCommand(draw.Id), CancellationToken.None);

        Assert.Equal(42UL, Assert.Single(channels!));
        Assert.NotNull(sent);
        Assert.Equal("-# 🏆 Bumble Bee Brawl\n### Quarterfinals #1\nAda vs Kei", sent!.Header!.Markdown);

        var blocks = sent.Blocks.ToList();
        var sections = blocks.OfType<RichBotSection>().ToArray();
        Assert.Equal(2, sections.Length);
        Assert.Contains("`1`", sections[0].Markdown);
        Assert.Contains("District 1", sections[0].Markdown);
        Assert.NotNull(sections[0].Thumbnail);
        Assert.Contains("`3`", sections[1].Markdown);
        Assert.Contains("HELD", sections[1].Markdown);
        var vetoes = blocks.OfType<RichBotText>().First(t => t.Markdown.Contains("VETOED"));
        Assert.Contains("~~Achluoias~~", vetoes.Markdown);
        Assert.Contains("~~Chimera~~", vetoes.Markdown);
        Assert.True(blocks.IndexOf(vetoes) > blocks.IndexOf(sections[1]));
        Assert.Contains("2 to play · 2 vetoed · 1 held", blocks.OfType<RichBotText>().Last().Markdown);
        Assert.Contains(draw.Slug.ToString(), Assert.Single(sent.Links).Url.ToString());
    }

    [Fact]
    public async Task WithoutTheNewRandomizerAPushGoesByTheTournamentsSettingsAsBefore()
    {
        LogIn();
        TheNewRandomizerIs(false);
        var (withSettings, without) = (Guid.NewGuid(), Guid.NewGuid());
        _mediator.Setup(m => m.Send(It.IsAny<GetTournamentDiscordChannelQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ulong?)42);
        _mediator.Setup(m => m.Send(new GetTournamentQuery(withSettings), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TournamentConfiguration(new ScoringConfiguration()) { Name = "Bumble Bee Brawl" });
        _mediator.Setup(m => m.Send(new GetTournamentQuery(without), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix, null, null, It.IsAny<IEnumerable<Guid>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var draws = new[] { withSettings, without }.Select(tournament =>
        {
            RolesAre(tournament, new UserTournamentRole(tournament, _user.Id, TournamentRole.HeadTournamentOrganizer));
            var draw = Draw(tournament) with { Name = "Quarterfinals #1", WhosPlaying = "Ada vs Kei" };
            _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);
            return draw;
        }).ToArray();

        await BuildSaga().Handle(new PushDrawToDiscordCommand(draws[0].Id), CancellationToken.None);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            BuildSaga().Handle(new PushDrawToDiscordCommand(draws[1].Id), CancellationToken.None));

        _bot.Verify(b => b.SendRichMessages(It.Is<IEnumerable<RichBotMessage>>(messages =>
                messages.Single().Header!.Markdown == "-# 🏆 Bumble Bee Brawl\n### Quarterfinals #1"),
            It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()), Times.Once);
        _bot.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "BOT-018")]
    public async Task AnXXDrawWritesOutItsHalfDoublesPlayedOrVetoed()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.Assistant));
        var played = new ChartBuilder().WithMix(MixEnum.XX).WithSongName("Conflict").WithType(ChartType.HalfDouble)
            .WithLevel(12).Build();
        var vetoed = new ChartBuilder().WithMix(MixEnum.XX).WithSongName("Achluoias").WithType(ChartType.HalfDouble)
            .WithLevel(10).Build();
        var draw = new DrawDto(Guid.NewGuid(), Guid.NewGuid(), MixEnum.XX, tournamentId, new[]
        {
            new DrawCardDto(Guid.NewGuid(), played.Id, 1, DrawCardState.None),
            new DrawCardDto(Guid.NewGuid(), vetoed.Id, 2, DrawCardState.Vetoed)
        }, "R1 - Ada vs Kei");
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);
        _mediator.Setup(m => m.Send(It.IsAny<GetTournamentDiscordChannelQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ulong?)42);
        _mediator.Setup(m => m.Send(It.IsAny<GetTournamentNameQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("Bumble Bee Brawl");
        _charts.Setup(c => c.GetCharts(MixEnum.XX, null, null, It.IsAny<IEnumerable<Guid>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(new[] { played, vetoed });

        await BuildSaga().Handle(new PushDrawToDiscordCommand(draw.Id), CancellationToken.None);

        _bot.Verify(b => b.SendRichMessages(It.Is<IEnumerable<RichBotMessage>>(messages =>
                messages.Single().Header!.Markdown == "-# 🏆 Bumble Bee Brawl\n### R1 - Ada vs Kei"
                && messages.Single().Blocks.OfType<RichBotSection>().Single().Markdown == "`1` HD12 **Conflict**"
                && messages.Single().Blocks.OfType<RichBotText>()
                    .Any(t => t.Markdown == "-# VETOED\nHD10 ~~Achluoias~~")),
            It.IsAny<IEnumerable<ulong>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-014")]
    public async Task PushWithoutAConfiguredChannelSendsNothing()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        var draw = Draw(tournamentId);
        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.Assistant));
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);
        _mediator.Setup(m => m.Send(It.IsAny<GetTournamentDiscordChannelQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ulong?)null);

        await Assert.ThrowsAsync<RandomizerException>(() => BuildSaga()
            .Handle(new PushDrawToDiscordCommand(draw.Id), CancellationToken.None));

        _bot.Verify(b => b.SendRichMessages(It.IsAny<IEnumerable<RichBotMessage>>(), It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-014")]
    public async Task PersonalDrawsCannotPushToDiscord()
    {
        LogIn();
        var draw = Draw();
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);

        await Assert.ThrowsAsync<RandomizerException>(() => BuildSaga()
            .Handle(new PushDrawToDiscordCommand(draw.Id), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-002")]
    [Trait("Verifies", "TDRAW-014")]
    public async Task PushRequiresAStaffRole()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        var draw = Draw(tournamentId);
        RolesAre(tournamentId);
        _draws.Setup(d => d.GetDraw(draw.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draw);

        await Assert.ThrowsAsync<NotAuthorizedException>(() => BuildSaga()
            .Handle(new PushDrawToDiscordCommand(draw.Id), CancellationToken.None));

        _bot.Verify(b => b.SendRichMessages(It.IsAny<IEnumerable<RichBotMessage>>(), It.IsAny<IEnumerable<ulong>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TournamentSettingsWritesRequireAnOrganizerRole()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.Assistant));

        await Assert.ThrowsAsync<NotAuthorizedException>(() => BuildSaga().Handle(
            new SaveTournamentRandomSettingsCommand(tournamentId, "night settings", new RandomSettings()),
            CancellationToken.None));

        _settings.Verify(s => s.SaveTournamentSettings(It.IsAny<Guid>(), It.IsAny<Name>(),
            It.IsAny<RandomSettings>(), It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task OrganizersSaveTournamentSettings()
    {
        LogIn();
        var tournamentId = Guid.NewGuid();
        var settings = new RandomSettings();
        RolesAre(tournamentId, new UserTournamentRole(tournamentId, _user.Id, TournamentRole.TournamentOrganizer));

        await BuildSaga().Handle(
            new SaveTournamentRandomSettingsCommand(tournamentId, "night settings", settings, MixEnum.Phoenix2),
            CancellationToken.None);

        _settings.Verify(s => s.SaveTournamentSettings(tournamentId,
            It.Is<Name>(n => (string)n == "night settings"), settings, MixEnum.Phoenix2,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PRESET-006")]
    public async Task ShareLinkMintsThroughTheRepositoryForTheCurrentUser()
    {
        LogIn();
        var token = Guid.NewGuid();
        _settings.Setup(s => s.EnsureShareToken(_user.Id, It.Is<Name>(n => (string)n == "favorites"),
            MixEnum.Phoenix2, token, It.IsAny<CancellationToken>())).ReturnsAsync(token);

        var result = await BuildSaga().Handle(
            new CreateSettingsShareLinkCommand("favorites", MixEnum.Phoenix2, token), CancellationToken.None);

        Assert.Equal(token, result);
    }
}
