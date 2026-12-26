using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Handlers;
using ScoreTracker.Application.Queries;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class RenderShareCardHandlerTests
{
    [Fact]
    public async Task PrefetchWarmsThePortWithTheRequestedBatch()
    {
        var urls = new[] { "https://example.test/a.png", "https://example.test/b.png" };
        var renderer = new Mock<IShareCardRenderer>();
        var handler = new RenderShareCardHandler(renderer.Object);

        await handler.Handle(new PrefetchShareCardArtCommand(urls), CancellationToken.None);

        renderer.Verify(r => r.PrefetchImages(urls, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RendersTheRequestedCardThroughThePort()
    {
        var card = new TierListShareCard("Doubles 18", "Pass Difficulty", "Community", "#000000", "#000000",
            "#000000", "#000000", "#000000", "https://example.test/TierLists/Double/18", null,
            Array.Empty<TierListShareCard.Row>());
        var bytes = new byte[] { 1, 2, 3 };
        var renderer = new Mock<IShareCardRenderer>();
        renderer.Setup(r => r.RenderTierListCard(card, It.IsAny<CancellationToken>())).ReturnsAsync(bytes);
        var handler = new RenderShareCardHandler(renderer.Object);

        var result = await handler.Handle(new GetTierListShareCardQuery(card), CancellationToken.None);

        Assert.Same(bytes, result);
    }

    [Fact]
    public async Task DrawsTheRecapsPictureThroughThePort()
    {
        var card = new RecapShareCard("PLAYERONE", new RecapShareCard.Face(null, "P", 95), "2026", "Cool Head",
            new RecapShareCard.Sign("<path d=\"M0 0Z\"/>", 0, 0, 64, 64));
        var bytes = new byte[] { 1, 2, 3 };
        var renderer = new Mock<IShareCardRenderer>();
        renderer.Setup(r => r.RenderRecapCard(card, It.IsAny<CancellationToken>())).ReturnsAsync(bytes);

        Assert.Same(bytes, await new RenderShareCardHandler(renderer.Object).Handle(new GetRecapShareCardQuery(card), CancellationToken.None));
    }
}
