using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.PlayerProgress.Application;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class SessionGainsHandlerTests
{
    private static readonly DateTimeOffset Since = new(2026, 11, 18, 0, 0, 0, TimeSpan.Zero);

    private readonly Mock<IPlayerHighlightRepository> _highlights = new();
    private readonly Mock<IPlayerMilestoneRepository> _milestones = new();
    private readonly Guid _player = Guid.NewGuid();
    private readonly Guid _session = Guid.NewGuid();

    private SessionGainsHandler Handler() => new(_milestones.Object, _highlights.Object);

    private SessionMilestoneSum Sum(MilestoneKind kind, int titles = 0, int details = 0, double from = 0, double to = 0)
    {
        return new SessionMilestoneSum(_player, _session, kind, titles, details, to - from, from, to);
    }

    private void Kept(params SessionMilestoneSum[] sums)
    {
        _milestones.Setup(m => m.GetSessionSums(It.IsAny<MixEnum>(), Since, It.IsAny<IReadOnlyCollection<MilestoneKind>>(),
                It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DateTimeOffset _, IReadOnlyCollection<MilestoneKind> kinds, IReadOnlyCollection<string> _,
                CancellationToken _) => sums.Where(sum => kinds.Contains(sum.Kind)).ToArray());
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-003")]
    public async Task ASessionsMilestonesAreItsStats()
    {
        Kept(Sum(MilestoneKind.TitleCompleted, titles: 3), Sum(MilestoneKind.FolderPassLamp, details: 2),
            Sum(MilestoneKind.PumbilityGain, from: 16_150, to: 16_650), Sum(MilestoneKind.SinglesPumbilityGain, from: 100, to: 130),
            Sum(MilestoneKind.DoublesPumbilityGain, from: 100, to: 105));

        var gains = Assert.Single(await Handler().Handle(new GetSessionGainsQuery(MixEnum.Phoenix2, Since), CancellationToken.None));

        Assert.Equal(new SessionGainsRecord(_player, _session, 3, 2, 3, 500, 30, 5), gains);
    }

    [Theory]
    [InlineData(9_000, 9_900, 0)]
    [InlineData(9_900, 10_000, 1)]
    [InlineData(16_810, 16_990, 0)]
    [InlineData(16_990, 17_010, 1)]
    [Trait("Verifies", "ACTIVITY-003")]
    public async Task EveryLevelComeToCountsAGemsFirstToo(double from, double to, int levels)
    {
        Kept(Sum(MilestoneKind.PumbilityGain, from: from, to: to));

        var gains = await Handler().Handle(new GetSessionGainsQuery(MixEnum.Phoenix2, Since), CancellationToken.None);

        Assert.Equal(levels, Assert.Single(gains).LevelsReached);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-003")]
    public async Task AMixWithoutPumbilityGivesFoldersAlone()
    {
        Kept(Sum(MilestoneKind.TitleCompleted, titles: 3), Sum(MilestoneKind.FolderPassLamp, details: 2),
            Sum(MilestoneKind.PumbilityGain, from: 16_150, to: 16_650));

        var gains = Assert.Single(await Handler().Handle(new GetSessionGainsQuery(MixEnum.XX, Since), CancellationToken.None));

        Assert.Equal(new SessionGainsRecord(_player, _session, 0, 2, 0, 0, 0, 0), gains);
    }

    [Fact]
    public async Task PhoenixHasPumbilityAndNoLevels()
    {
        Kept(Sum(MilestoneKind.PumbilityGain, from: 9_900, to: 10_100));

        var gains = Assert.Single(await Handler().Handle(new GetSessionGainsQuery(MixEnum.Phoenix, Since), CancellationToken.None));

        Assert.Equal((200d, 0), (gains.Pumbility, gains.LevelsReached));
    }

    [Fact]
    public async Task TheTitleEverybodyStartsWithIsLeftOut()
    {
        Kept();

        await Handler().Handle(new GetSessionGainsQuery(MixEnum.Phoenix2, Since), CancellationToken.None);

        _milestones.Verify(m => m.GetSessionSums(MixEnum.Phoenix2, Since, It.IsAny<IReadOnlyCollection<MilestoneKind>>(),
            It.Is<IReadOnlyCollection<string>>(titles => titles.Contains("BEGINNER")), It.IsAny<CancellationToken>()));
    }
}
