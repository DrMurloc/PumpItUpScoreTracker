using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Services.HomeDashboard;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class WidgetHostRefreshTests : ComponentTestBase
{
    private readonly FakeUiHub _hub = new();
    private readonly Guid _me = Guid.NewGuid();
    private readonly TimeSpan _realDebounce = WidgetHost.RefreshDebounce;

    public WidgetHostRefreshTests()
    {
        WidgetHost.RefreshDebounce = TimeSpan.FromMilliseconds(40);

        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User)
            .Returns(new User(_me, "Me", true, null, new Uri("https://piu.test/me.png"), null));

        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerStatsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Stats());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityOverviewRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RivalSubject>());
        Mediator.Setup(m => m.Send(It.IsAny<GetWeeklyChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<WeeklyTournamentChart>());
        Mediator.Setup(m => m.Send(It.IsAny<GetWeeklyChartEntriesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<WeeklyTournamentEntry>());
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        Services.AddSingleton<IUiNotificationHub>(_hub);
        Services.AddSingleton(Mock.Of<IUserRepository>());
        Services.AddSingleton(Mock.Of<IDateTimeOffsetAccessor>());
        Services.AddScoped<CommunityGlowReader>();
        Services.AddScoped<ChartCatalogCache>();
        this.RenderInteractive();
    }

    protected override void Dispose(bool disposing)
    {
        WidgetHost.RefreshDebounce = _realDebounce;
        base.Dispose(disposing);
    }

    private IRenderedComponent<WidgetHost> RenderHost(string typeId, bool editMode = false, string configJson = "{}")
    {
        var widget = new HomePageWidgetRecord(Guid.NewGuid(), typeId, null, 0, "1x1", configJson, 1);
        return RenderComponent<WidgetHost>(p => p
            .Add(h => h.Widget, widget)
            .Add(h => h.EffectiveMix, MixEnum.Phoenix)
            .Add(h => h.EditMode, editMode));
    }

    private Task PublishStats()
    {
        return _hub.PublishAsync(UiTopics.User(_me),
            new PlayerStatsUpdatedEvent(_me, Stats(), MixEnum.Phoenix));
    }

    private Task PublishImportStatus(string status)
    {
        return _hub.PublishAsync(UiTopics.User(_me),
            new ImportStatusUpdatedEvent(_me, status, Array.Empty<RecordedPhoenixScore>(),
                MixEnum.Phoenix));
    }

    private PlayerStatsRecord Stats()
    {
        return new PlayerStatsRecord(_me, 5000, 26, 100, 0, 0,
            SkillRating: 868, SkillScore: 900000, SkillLevel: 21.5,
            SinglesRating: 852, SinglesScore: 900000, SinglesLevel: 21.3,
            DoublesRating: 774, DoublesScore: 880000, DoublesLevel: 19.9,
            CompetitiveLevel: 20.61, SinglesCompetitiveLevel: 21.34, DoublesCompetitiveLevel: 19.87);
    }

    [Fact]
    [Trait("Verifies", "HOME-019")]
    public void AnalysisWidgetsSubscribeToTheStatsSignalOnly()
    {
        RenderHost("pumbility");

        var subscription = Assert.Single(_hub.Subscriptions);
        Assert.Equal(UiTopics.User(_me), subscription.Topic);
        Assert.Equal(typeof(PlayerStatsUpdatedEvent), subscription.MessageType);
    }

    [Fact]
    [Trait("Verifies", "HOME-019")]
    public void ScoreWidgetsSubscribeToTheImportSignalOnly()
    {
        RenderHost("weekly-challenge");

        var subscription = Assert.Single(_hub.Subscriptions);
        Assert.Equal(UiTopics.User(_me), subscription.Topic);
        Assert.Equal(typeof(ImportStatusUpdatedEvent), subscription.MessageType);
    }

    [Fact]
    [Trait("Verifies", "HOME-019")]
    public async Task ABurstOfStatsEventsCoalescesIntoOneReload()
    {
        var cut = RenderHost("pumbility");
        cut.WaitForAssertion(() => Mediator.Verify(
            m => m.Send(It.IsAny<GetPlayerStatsQuery>(), It.IsAny<CancellationToken>()), Times.Once));

        await PublishStats();
        await PublishStats();
        await PublishStats();

        cut.WaitForAssertion(() => Mediator.Verify(
                m => m.Send(It.IsAny<GetPlayerStatsQuery>(), It.IsAny<CancellationToken>()),
                Times.Exactly(2)),
            TimeSpan.FromSeconds(2));
        await Task.Delay(200);
        Mediator.Verify(m => m.Send(It.IsAny<GetPlayerStatsQuery>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "HOME-019")]
    public async Task ProgressTicksDoNotReloadOnlyTheTerminalStatusDoes()
    {
        var cut = RenderHost("weekly-challenge");
        cut.WaitForAssertion(() => Mediator.Verify(
            m => m.Send(It.IsAny<GetWeeklyChartsQuery>(), It.IsAny<CancellationToken>()), Times.Once));

        await PublishImportStatus("Saving 12 of 300");
        await Task.Delay(200);
        Mediator.Verify(m => m.Send(It.IsAny<GetWeeklyChartsQuery>(), It.IsAny<CancellationToken>()),
            Times.Once);

        await PublishImportStatus("Charts finished saving");
        cut.WaitForAssertion(() => Mediator.Verify(
                m => m.Send(It.IsAny<GetWeeklyChartsQuery>(), It.IsAny<CancellationToken>()),
                Times.Exactly(2)),
            TimeSpan.FromSeconds(2));
    }

    [Fact]
    [Trait("Verifies", "HOME-019")]
    public async Task ARefreshLandingMidEditWaitsForDone()
    {
        var cut = RenderHost("pumbility", editMode: true);
        cut.WaitForAssertion(() => Mediator.Verify(
            m => m.Send(It.IsAny<GetPlayerStatsQuery>(), It.IsAny<CancellationToken>()), Times.Once));

        await PublishStats();
        await Task.Delay(200);
        Mediator.Verify(m => m.Send(It.IsAny<GetPlayerStatsQuery>(), It.IsAny<CancellationToken>()),
            Times.Once);

        cut.SetParametersAndRender(p => p.Add(h => h.EditMode, false));

        cut.WaitForAssertion(() => Mediator.Verify(
                m => m.Send(It.IsAny<GetPlayerStatsQuery>(), It.IsAny<CancellationToken>()),
                Times.Exactly(2)),
            TimeSpan.FromSeconds(2));
    }

    private IRenderedComponent<WidgetHost> RenderSuggestions(SuggestedGoal goal, bool drawnFromMore,
        bool editMode = false)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetRecommendedChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ChartRecommendation(RecommendationCategories.ToDo, Guid.NewGuid(), string.Empty,
                    DrawnFromMore: drawnFromMore)
            });
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
        return RenderHost("suggested-charts", editMode,
            WidgetConfigJson.Write(new SuggestedChartsConfig { Goal = goal }));
    }

    [Theory]
    [InlineData(true, false, 1)]
    [InlineData(true, true, 0)]
    [InlineData(false, false, 0)]
    [InlineData(false, true, 0)]
    [Trait("Verifies", "SUGGEST-024")]
    public void ToDoOffersItsShuffleOutsideEditModeWhileMoreChartsCompeteThanItLists(bool drawnFromMore,
        bool editMode, int offered)
    {
        var cut = RenderSuggestions(SuggestedGoal.ToDo, drawnFromMore, editMode);

        Assert.Equal(offered, cut.FindAll("button[title='Shuffle suggestions']").Count);
    }

    [Theory]
    [InlineData(SuggestedGoal.TitleHunt, false)]
    [InlineData(SuggestedGoal.ToDo, true)]
    [Trait("Verifies", "SUGGEST-024")]
    public async Task AManualRefreshStandsDownAQueuedOneInsteadOfBeingReRolledByIt(SuggestedGoal goal,
        bool drawnFromMore)
    {
        WidgetHost.RefreshDebounce = TimeSpan.FromSeconds(1);
        var cut = RenderSuggestions(goal, drawnFromMore);
        cut.WaitForAssertion(() => Mediator.Verify(
            m => m.Send(It.IsAny<GetRecommendedChartsQuery>(), It.IsAny<CancellationToken>()), Times.Once));

        var shuffle = Assert.Single(cut.FindAll("button[title='Shuffle suggestions']"));
        await PublishStats();
        await shuffle.ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => Mediator.Verify(
                m => m.Send(It.IsAny<GetRecommendedChartsQuery>(), It.IsAny<CancellationToken>()),
                Times.Exactly(2)),
            TimeSpan.FromSeconds(2));
        await Task.Delay(1400);
        Mediator.Verify(m => m.Send(It.IsAny<GetRecommendedChartsQuery>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    private sealed class FakeUiHub : IUiNotificationHub
    {
        private readonly List<Entry> _subscriptions = new();

        public IReadOnlyList<Entry> Subscriptions => _subscriptions;

        public IDisposable Subscribe<T>(string topic, Func<T, Task> handler)
        {
            var entry = new Entry(topic, typeof(T), handler);
            _subscriptions.Add(entry);
            return new Unsubscriber(() => _subscriptions.Remove(entry));
        }

        public async Task PublishAsync<T>(string topic, T message)
        {
            foreach (var entry in _subscriptions.ToArray())
                if (entry.Topic == topic && entry.MessageType == typeof(T))
                    try
                    {
                        await ((Func<T, Task>)entry.Handler)(message);
                    }
                    catch
                    {
                    }
        }

        internal sealed record Entry(string Topic, Type MessageType, object Handler);

        private sealed class Unsubscriber : IDisposable
        {
            private readonly Action _dispose;

            public Unsubscriber(Action dispose)
            {
                _dispose = dispose;
            }

            public void Dispose()
            {
                _dispose();
            }
        }
    }
}
