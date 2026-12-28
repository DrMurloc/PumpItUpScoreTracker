using Bunit;
using Xunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Application;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.Web.Components.Randomizer;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.UiNotifications;
using System.Text.Json;

namespace ScoreTracker.Tests.Components.Randomizer;

public abstract class RandomizerTestBase : ComponentTestBase
{
    private static readonly JsonSerializerOptions Json = new() { Converters = { Name.Converter, PhoenixScore.Converter } };

    protected RandomizerTestBase()
    {
        JSInterop.SetupModule("./js/chart-randomizer.js").Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IDateTimeOffsetAccessor>(Clock);
        Services.AddSingleton(Options.Create(Json));
        Services.AddSingleton<IUiNotificationHub>(new UiNotificationHub());
        Services.AddSingleton<PageDockService>();
        Services.AddSingleton<DrawKeeper>(services => new DrawKeeper(services.GetRequiredService<IServiceScopeFactory>(), NullLogger<DrawKeeper>.Instance));
        this.RenderInteractive();
        foreach (var level in Enumerable.Range(10, 15))
        foreach (var i in Enumerable.Range(1, 6))
            Charts.With($"Song {level} {i} S{level}", $"Tune {level} {i} D{level}");
        On(MixEnum.Phoenix2);
        Mediator.Setup(m => m.Send(It.IsAny<KeepDrawCommand>(), It.IsAny<CancellationToken>()))
            .Returns((IRequest<DrawDto> asked, CancellationToken _) => Task.FromResult(Keep((KeepDrawCommand)asked)));
        Mediator.Setup(m => m.Send(It.IsAny<GetActiveDrawQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => Kept);
    }

    internal AMixToFilter Charts { get; private set; } = new();

    protected Hand Clock { get; } = new();

    protected DrawDto? Kept { get; set; }

    protected int Saves { get; private set; }

    protected async Task<int> SavesAsync()
    {
        await Services.GetRequiredService<DrawKeeper>().SettledAsync(Owner.Id);
        return Saves;
    }

    protected bool SavesFail { get; set; }

    private DrawDto Keep(KeepDrawCommand asked)
    {
        if (SavesFail) throw new InvalidOperationException();
        Saves++;
        return Kept = new DrawDto(Guid.NewGuid(), Kept?.Slug ?? asked.SlugOfAFirstOne ?? Guid.NewGuid(), asked.Draw.Mix, null,
            asked.Draw.Cards.Select((card, i) => new DrawCardDto(card.Id, card.ChartId, i + 1, card.State, card.Bucket, card.IsKept)).ToArray(), Plan: asked.Draw.Plan);
    }

    internal void On(MixEnum mix, AMixToFilter? charts = null)
    {
        Charts = charts ?? Charts;
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        Charts.Answers(Mediator);
        var levels = new Mock<IChartScoringLevelRepository>();
        levels.Setup(l => l.GetScoringLevels(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, double>());
        var saga = new DealSaga(Mediator.Object, CurrentUser.Object, new Dice(7), levels.Object);
        Answer<DealDrawQuery, OpenDraw>(saga.Handle);
        Answer<DealCardQuery, DealtCard?>(saga.Handle);
        Answer<GetNextDealQuery, NextDeal>(saga.Handle);
        Answer<LayInOrderQuery, OpenDraw>(saga.Handle);
        Answer<GetPlanFromSettingsQuery, DrawPlan>(saga.Handle);
        Answer<GetDrawWithPlanQuery, DrawDto>(saga.Handle);
    }

    protected void SignIn()
    {
        CurrentUser.Setup(c => c.IsLoggedIn).Returns(true);
        CurrentUser.Setup(c => c.User).Returns(Owner);
    }

    protected void Remembers(string setting, string value) =>
        UiSettings.Setup(s => s.GetSetting(setting, It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync(value);

    protected IRenderedComponent<RandomizerPage> Page()
    {
        var page = RenderComponent<RandomizerPage>();
        page.WaitForElement(".rz-line");
        return page;
    }

    protected IRenderedComponent<RandomizerPage> PageThatWaits(params string[] buckets)
    {
        var plan = DrawPlan.From(buckets.Select((bucket, i) => DrawBucket.From(i + 1, int.Parse(bucket[..bucket.IndexOf(' ')]), bucket[(bucket.IndexOf(' ') + 1)..])));
        Address($"/ChartRandomizer#{DrawLink.Write(new OpenDraw(MixEnum.Phoenix2, plan, []))}");
        return Page();
    }

    protected async Task<IRenderedComponent<RandomizerPage>> PageOfAsync(params string[] buckets)
    {
        var page = PageThatWaits(buckets);
        await DrawAsync(page);
        Assert.Empty(page.FindAll("[data-down]"));
        return page;
    }

    protected void Address(string address) => Services.GetRequiredService<NavigationManager>().NavigateTo(address);

    protected static string[] CardsOn(IRenderedFragment page) => page.FindAll(".rz-line > [data-card]").Select(card =>
        card.QuerySelector(".piu-hide")!.TextContent.TrimEnd(',', ' ').Replace(", Single ", " S").Replace(", Double ", " D") + (card.HasAttribute("data-stepped") ? " (back)" : "")).ToArray();

    protected static string FilterOn(IRenderedFragment page) => page.FindComponent<FilterField>().Instance.Value;

    protected static string DrawSays(IRenderedFragment page) => page.Find(".rz-draw button").GetAttribute("aria-label")!;

    protected static string[] RowsOn(IRenderedFragment page) => page.FindAll(".rz-bucket").Select(row => row.GetAttribute("aria-label")!).ToArray();

    protected async Task DrawAsync(IRenderedFragment page)
    {
        await page.Find(".rz-draw button").ClickAsync(new MouseEventArgs());
        Clock.Goes(2);
    }

    protected async Task StrokeAsync(IRenderedFragment page, string levels)
    {
        await page.Find(".rz-map .piu-levelmap").TriggerEventAsync("onlevelspicked", new LevelsPickedEventArgs { Number = ++_strokes, To = levels });
        Clock.Goes(2);
    }

    private int _strokes;
    private int _questions;

    protected async Task WriteAsync(IRenderedFragment page, string text, bool isDone = true)
    {
        var field = page.Find(".piu-filterfield");
        await field.TriggerEventAsync("onfilterasked", new FilterAskedEventArgs
        {
            Put = int.Parse(field.GetAttribute("data-puts")!), Number = ++_questions, Text = text, Caret = text.Length, Wish = isDone ? FilterWish.Run : FilterWish.Fits
        });
    }

    protected async Task OpenMenuAsync(IRenderedFragment page, int card, string act)
    {
        await page.FindAll(".rz-line > [data-card] .dots button")[card].ClickAsync(new MouseEventArgs());
        await page.FindAll(".rz-change .act").Single(button => button.TextContent == act).ClickAsync(new MouseEventArgs());
        Clock.Goes(2);
    }

    protected Task PressAsync(IRenderedFragment page, string words) =>
        page.FindAll("button").First(button => button.TextContent.Trim() == words || button.GetAttribute("aria-label") == words).ClickAsync(new MouseEventArgs());

    private void Answer<TQuery, TAnswer>(Func<TQuery, CancellationToken, Task<TAnswer>> handle) where TQuery : IRequest<TAnswer> =>
        Mediator.Setup(m => m.Send(It.IsAny<TQuery>(), It.IsAny<CancellationToken>())).Returns((IRequest<TAnswer> asked, CancellationToken cancelled) => handle((TQuery)asked, cancelled));

    protected sealed class Hand : IDateTimeOffsetAccessor
    {
        public DateTimeOffset Now { get; private set; } = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

        public void Goes(double seconds) => Now = Now.AddSeconds(seconds);
    }
}
