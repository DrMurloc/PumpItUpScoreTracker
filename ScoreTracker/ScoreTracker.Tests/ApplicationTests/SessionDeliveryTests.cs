using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.CommunityTools.Application;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class SessionDeliveryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Player = Guid.Parse("5a0c7e12-6d3f-4b89-9e41-2f7b8c1d0a36");

    private readonly Mock<IToolMakerBanRepository> _bans = new();
    private readonly Mock<IWebhookDeliveryClient> _servers = new();
    private readonly Mock<IToolRepository> _tools = new();

    private Tool ThereIs(string name)
    {
        var tool = Tool.Create(Guid.NewGuid(), Guid.NewGuid(), Name.From(name), Now);
        tool.SetWebhook(WebhookMode.PiuGameSession, new Uri($"https://{name.ToLowerInvariant()}.example/piu"), 0, hasOutboundHeader: true);
        tool.MarkWebhookVerified(Now);
        _tools.Setup(t => t.GetTool(tool.Id, It.IsAny<CancellationToken>())).ReturnsAsync(tool);
        return tool;
    }

    private void VerifyHandedTo(Tool tool, Func<Times> times)
    {
        _servers.Verify(s => s.Post(tool.WebhookUrl!, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), times);
    }

    [Fact]
    [Trait("Verifies", "PGSESS-001")]
    [Trait("Verifies", "REVIEW-012")]
    public async Task ABannedMakersToolIsHandedNoSessionAndTheNextOneIs()
    {
        var (banned, other) = (ThereIs("Mirror"), ThereIs("Tracker"));
        _tools.Setup(t => t.GetSharesForUser(Player, It.IsAny<CancellationToken>())).ReturnsAsync(
            [new ToolShareRecord(banned.Id, Player, ShareSource.Direct, Now), new ToolShareRecord(other.Id, Player, ShareSource.Direct, Now)]);
        _bans.Setup(b => b.GetBan(banned.OwnerUserId, It.IsAny<CancellationToken>())).ReturnsAsync(new ToolMakerBan(banned.OwnerUserId, Now, Guid.NewGuid(), null));
        _servers.Setup(s => s.Post(It.IsAny<Uri>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(WebhookDeliveryOutcome.Success(200, 5));

        await new SessionDeliveryClient(_tools.Object, _servers.Object, Mock.Of<IToolSecretReader>(), Mock.Of<IToolActivityRepository>(), _bans.Object, FakeDateTime.At(Now).Object,
            NullLogger<SessionDeliveryClient>.Instance).DeliverSession(Player, MixEnum.Phoenix2, RedactedString.From("made-up"), "NIGHTJAR#7");

        VerifyHandedTo(banned, Times.Never);
        VerifyHandedTo(other, Times.Once);
    }
}
