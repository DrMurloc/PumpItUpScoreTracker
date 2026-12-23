using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class DifficultyGlowTests
{
    private static readonly Guid Hard = Guid.NewGuid();
    private static readonly Guid Easy = Guid.NewGuid();
    private static readonly Guid Neither = Guid.NewGuid();

    [Fact]
    [Trait("Verifies", "HMLIST-010")]
    public async Task EachEndOfTheFolderGetsItsOwnGlow()
    {
        var glow = Build(Settings(null), loggedIn: true);

        Assert.Equal(DifficultyGlowKind.Hard, await glow.GlowFor(MixEnum.Phoenix2, Hard));
        Assert.Equal(DifficultyGlowKind.Easy, await glow.GlowFor(MixEnum.Phoenix2, Easy));
        Assert.Equal(DifficultyGlowKind.None, await glow.GlowFor(MixEnum.Phoenix2, Neither));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-010")]
    public async Task AChartInBothListsGlowsRed()
    {
        var reader = Reader();
        reader.Setup(h => h.GetMostHeldCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Entry(Hard) });
        var glow = Build(Settings(null), loggedIn: true, reader);

        Assert.Equal(DifficultyGlowKind.Hard, await glow.GlowFor(MixEnum.Phoenix2, Hard));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-011")]
    public async Task ASignedOutViewerGetsTheDefaultWithoutTouchingSettings()
    {
        var settings = new Mock<IUiSettingsAccessor>();
        settings.Setup(s => s.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ThrowsAsync(new InvalidOperationException("JavaScript interop calls cannot be issued at this time"));

        var glow = Build(settings, loggedIn: false);

        Assert.Equal(DifficultyGlowKind.Hard, await glow.GlowFor(MixEnum.Phoenix2, Hard));
        Assert.Equal(DifficultyGlowKind.Easy, await glow.GlowFor(MixEnum.Phoenix2, Easy));
        settings.Verify(s => s.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HMLIST-011")]
    public async Task ASignedInViewerWhoTurnedTheGlowOffSeesNeitherEnd()
    {
        var settings = new Mock<IUiSettingsAccessor>();
        settings.Setup(s => s.GetSetting("Universal__HideHardmodeMark", It.IsAny<CancellationToken>(),
                It.IsAny<Guid?>()))
            .ReturnsAsync("true");

        var glow = Build(settings, loggedIn: true);

        Assert.Equal(DifficultyGlow.SettingKey, "Universal__HideHardmodeMark");
        Assert.Equal(DifficultyGlowKind.None, await glow.GlowFor(MixEnum.Phoenix2, Hard));
        Assert.Equal(DifficultyGlowKind.None, await glow.GlowFor(MixEnum.Phoenix2, Easy));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-009")]
    public async Task TheSettingAndBothListsAreReadOnceHoweverManyBubblesAsk()
    {
        var answer = new TaskCompletionSource<string?>();
        var settings = new Mock<IUiSettingsAccessor>();
        settings.Setup(s => s.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .Returns(answer.Task);
        var reader = Reader();
        var glow = Build(settings, loggedIn: true, reader);

        var bubbles = Enumerable.Range(0, 40)
            .Select(i => glow.GlowFor(MixEnum.Phoenix2, i % 2 == 0 ? Hard : Easy)).ToArray();
        answer.SetResult(null);
        await Task.WhenAll(bubbles);

        settings.Verify(s => s.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()),
            Times.Once);
        reader.Verify(h => h.GetQualifyingCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
        reader.Verify(h => h.GetMostHeldCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ATransientReadFailureDoesNotPoisonTheCircuit()
    {
        var reader = Reader();
        var calls = 0;
        reader.Setup(h => h.GetMostHeldCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .Returns(() => ++calls == 1
                ? Task.FromException<IReadOnlyList<HardmodeChartEntry>>(new TimeoutException("transient"))
                : Task.FromResult<IReadOnlyList<HardmodeChartEntry>>(new[] { Entry(Easy) }));
        var glow = Build(Settings(null), loggedIn: true, reader);

        await Assert.ThrowsAsync<TimeoutException>(() => glow.GlowFor(MixEnum.Phoenix2, Easy));

        Assert.Equal(DifficultyGlowKind.Easy, await glow.GlowFor(MixEnum.Phoenix2, Easy));
        Assert.Equal(2, calls);
    }

    [Fact]
    [Trait("Verifies", "HMLIST-010")]
    public async Task AMixWithNoCensusGlowsNothing()
    {
        var glow = Build(Settings(null), loggedIn: true);

        Assert.Equal(DifficultyGlowKind.None, await glow.GlowFor(MixEnum.Phoenix, Hard));
        Assert.Equal(DifficultyGlowKind.None, await glow.GlowFor(MixEnum.Phoenix, Easy));
    }

    private static HardmodeChartEntry Entry(Guid chartId) =>
        new(chartId, ChartType.Single, 21, 0, 0, 40, 10);

    private static Mock<IUiSettingsAccessor> Settings(string? stored)
    {
        var settings = new Mock<IUiSettingsAccessor>();
        settings.Setup(s => s.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync(stored);
        return settings;
    }

    private static Mock<IHardmodeChartReader> Reader()
    {
        var reader = new Mock<IHardmodeChartReader>();
        reader.Setup(h => h.GetQualifyingCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<HardmodeChartEntry>());
        reader.Setup(h => h.GetMostHeldCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<HardmodeChartEntry>());
        reader.Setup(h => h.GetQualifyingCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Entry(Hard) });
        reader.Setup(h => h.GetMostHeldCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Entry(Easy) });
        return reader;
    }

    private static DifficultyGlow Build(Mock<IUiSettingsAccessor> settings, bool loggedIn,
        Mock<IHardmodeChartReader>? reader = null)
    {
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.IsLoggedIn).Returns(loggedIn);
        return new DifficultyGlow((reader ?? Reader()).Object, settings.Object, currentUser.Object);
    }
}
