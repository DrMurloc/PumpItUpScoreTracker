using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Bunit;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.Progress;
using ScoreTracker.Web.Services.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class TitlesPageMixTests : ComponentTestBase
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IUiSettingsAccessor> _settings = new();

    public TitlesPageMixTests()
    {
        CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(false);
        Services.AddSingleton(_mediator.Object);
        Services.AddSingleton(_settings.Object);
    }

    private IRenderedComponent<Titles> RenderAt(MixEnum mix)
    {
        _settings.Setup(s => s.GetSelectedMix()).ReturnsAsync(mix);
        return RenderComponent<Titles>();
    }

    [Fact]
    [Trait("Verifies", "CURMIX-008")]
    [Trait("Verifies", "CURMIX-009")]
    [Trait("Verifies", "TITLE-001")]
    public void APrePrime2MixSaysTitlesNeverExistedThere()
    {
        var cut = RenderAt(MixEnum.Prex3);

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Pump It Up didn't award titles until Prime 2.", cut.Markup);
            Assert.DoesNotContain("yet.", cut.Markup);
        });
    }

    [Fact]
    [Trait("Verifies", "CURMIX-008")]
    [Trait("Verifies", "CURMIX-009")]
    [Trait("Verifies", "TITLE-001")]
    public void Prime2SaysTheLadderIsNotBuiltYet()
    {
        var cut = RenderAt(MixEnum.Prime2);

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("isn't available for Prime 2 yet.", cut.Markup);
            Assert.DoesNotContain("didn't award titles", cut.Markup);
        });
    }

    [Fact]
    public void AMixWithNoLadderIssuesNoTitleQueries()
    {
        RenderAt(MixEnum.Prime);

        _mediator.Verify(m => m.Send(It.IsAny<GetTitleProgressQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _mediator.Verify(m => m.Send(It.IsAny<GetTitleRarityQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "TITLE-001")]
    public void XXStillLoadsItsLadder()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetTitleProgressQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<TitleProgress>().AsEnumerable());
        _mediator.Setup(m => m.Send(It.IsAny<GetTitleRarityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TitleRarityRecord(new Dictionary<Name, int>(), 0));

        var cut = RenderAt(MixEnum.XX);

        cut.WaitForAssertion(() => Assert.DoesNotContain("didn't award titles", cut.Markup));
        _mediator.Verify(m => m.Send(It.IsAny<GetTitleProgressQuery>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
