using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.Recaps.Domain;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class HasRecapHandlerTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "DECK-024")]
    public async Task SomebodyHasARecapWhenThatOneHoldsTheirs(bool hasOne)
    {
        var player = Guid.NewGuid();
        var recaps = new Mock<IRecapRepository>();
        recaps.Setup(r => r.GetSummaries("2026", It.Is<IReadOnlyCollection<Guid>>(asked => asked.Single() == player), It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasOne ? new Dictionary<Guid, RecapSummary> { [player] = new(false) } : new Dictionary<Guid, RecapSummary>());

        Assert.Equal(hasOne, await new HasRecapHandler(recaps.Object).Handle(new HasRecapQuery("2026", player), CancellationToken.None));
    }
}
