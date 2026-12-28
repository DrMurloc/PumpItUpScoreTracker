using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.Components.Search;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using Xunit;
using User = ScoreTracker.Domain.Models.User;

namespace ScoreTracker.Tests.Components;

public sealed class ScoreCalculatorPlaysControllerTests
{
    private readonly Mock<IUiSettingsAccessor> _settings = new();

    [Theory]
    [Trait("Verifies", "HMLIST-010")]
    [Trait("Verifies", "HMLIST-011")]
    [Trait("Verifies", "PSCALC-020")]
    [InlineData(MixEnum.Phoenix2, null, "rare")]
    [InlineData(MixEnum.Phoenix2, "true", null)]
    [InlineData(MixEnum.Phoenix, null, null)]
    public async Task APlaySaysHowItsBubbleGlowsUnlessThePlayerSwitchedItOff(MixEnum mix, string? switchedOff, string? glow)
    {
        _settings.Setup(settings => settings.GetSetting(DifficultyGlow.SettingKey, It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync(switchedOff);

        var play = await PlayOn(mix);

        Assert.Equal((glow, glow == null ? null : BubbleGlow.Rare.Reason(SearchDestinationsBuilderTests.Texts)), (Of("glow"), Of("why")));
        Assert.EndsWith("s21.png", Of("bubble"));

        string? Of(string field) => (string?)play.GetType().GetProperty(field)!.GetValue(play);
    }

    private async Task<object> PlayOn(MixEnum mix)
    {
        var player = new User(Guid.NewGuid(), "PlayerSix", true, null, new Uri("https://piu.test/six.png"), null);
        var reader = Mock.Of<ICurrentUserAccessor>(user => user.IsLoggedIn && user.User == player);
        var chart = ChartSlugsTests.BuildChart(Guid.NewGuid(), "Conflict", mix, 21, ChartType.Single);
        var hardmode = new Mock<IHardmodeChartReader>();
        hardmode.Setup(charts => charts.GetQualifyingCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync([new HardmodeChartEntry(chart.Id, chart.Type, 21, 0, 0, 0, 0)]);
        hardmode.Setup(charts => charts.GetMostHeldCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { chart });
        mediator.Setup(m => m.Send(It.IsAny<GetJudgedPlaysQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { new ScoreJournalEntry(DateTimeOffset.UnixEpoch, ScoreJournalEntry.OfficialImportSource, player.Id, chart.Id, null, null, false, mix, Judgements: new JudgementCounts(950, 40, 5, 3, 2, 900)) });
        var controller = new ScoreCalculatorPlaysController(mediator.Object, reader, new DifficultyGlow(hardmode.Object, _settings.Object, reader), SearchDestinationsBuilderTests.Texts);

        var answer = Assert.IsType<JsonResult>(await controller.MyPlays(mix.ToString(), CancellationToken.None));
        return Assert.Single(Assert.IsAssignableFrom<System.Collections.IEnumerable>(answer.Value).Cast<object>());
    }
}
