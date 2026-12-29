using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Contracts.Events;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Randomizer;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public abstract class TournamentTestBase : RandomizerTestBase
{
    protected const string NoRole = "User is not authorized to operate this tournament's draws.";
    protected const string Finals = "Song 20 1 S20, Song 20 2 S20, Song 20 3 S20, Tune 21 1 D21, Tune 21 2 D21";

    private readonly Dictionary<Guid, DrawDto> _kept = [];
    private TournamentRole? _role;

    protected TournamentTestBase()
    {
        JSInterop.SetupModule("./js/tournament.js").Mode = JSRuntimeMode.Loose;
        JSInterop.SetupVoid("PIU.toast", _ => true).SetVoidResult();
        Toggles.Set(FeatureToggle.Randomizer, FeatureState.Live);
        Answer<GetTournamentDrawsQuery, IEnumerable<DrawDto>>((_, _) => Read(_kept.Values.ToArray().AsEnumerable()));
        Answer<GetDrawBySlugQuery, DrawDto?>((asked, _) => Read(_kept.GetValueOrDefault(asked.Slug)));
        Answer<GetTournamentRandomSettingsQuery, IEnumerable<SavedRandomizerSettings>>((_, _) => Task.FromResult(Rounds.ToArray().AsEnumerable()));
        Answer<GetTournamentDiscordChannelQuery, ulong?>((_, _) => Task.FromResult(Channel));
        Does<AddTournamentPresetCommand>(async asked =>
        {
            Sent.Add(asked);
            await ArriveAsync();
            if (RoundAt(asked.Name) < 0) Rounds.Add(new SavedRandomizerSettings(asked.Name, new RandomSettings(), asked.Mix, asked.Plan));
        });
        Answer<SaveTournamentPresetCommand, bool>(async (asked, _) =>
        {
            Sent.Add(asked);
            await ArriveAsync();
            var at = RoundAt(asked.Name);
            if (at < 0) Rounds.Add(new SavedRandomizerSettings(asked.Name, new RandomSettings(), asked.Mix, asked.Plan));
            else Rounds[at] = Rounds[at] with { Mix = asked.Mix, Plan = asked.Plan };
            return at >= 0;
        });
        Answer<RenameTournamentPresetCommand, bool>(async (asked, _) =>
        {
            Sent.Add(asked);
            await ArriveAsync();
            var (at, other) = (RoundAt(asked.Name), RoundAt(asked.NewName));
            if (other >= 0 && other != at) return false;
            Rounds[at] = Rounds[at] with { SettingsName = asked.NewName };
            return true;
        });
        Does<DeleteTournamentRandomSettingsCommand>(async asked =>
        {
            Sent.Add(asked);
            await ArriveAsync();
            Rounds.RemoveAt(RoundAt(asked.SettingsName));
        });
        Answer<GetTournamentRolesQuery, IEnumerable<UserTournamentRole>>((_, _) => Task.FromResult(_role is { } role ? [new UserTournamentRole(Tournament, Owner.Id, role)] : Enumerable.Empty<UserTournamentRole>()));
        Answer<GetChartsQuery, IEnumerable<Chart>>((asked, _) => Task.FromResult(Charts.Answer(new FindChartsQuery(asked.Mix, "", null)).Charts!.Where(chart => asked.ChartIds!.Contains(chart.Id))));
        Answer<DrawMatchCommand, DrawDto>(async (asked, cancelled) =>
        {
            Sent.Add(asked);
            await ArriveAsync();
            var draw = asked.Draw.Cards.Count > 0 ? asked.Draw : await Mediator.Object.Send(new DealDrawQuery(asked.Draw), cancelled);
            var match = new DrawDto(Guid.NewGuid(), Guid.NewGuid(), draw.Mix, Tournament, CardsOf(draw), NamesOfDraws.NextFor(asked.NamedFor, _kept.Values.Select(one => one.Name)), draw.Plan, asked.WhosPlaying, null, Clock.Now, Clock.Now);
            return Lie(match);
        });
        Answer<DeleteMatchCommand, DrawDto>(async (asked, _) =>
        {
            var match = await FindAsync(asked, asked.DrawId);
            _kept.Remove(match.Slug);
            await TellAsync(match);
            return match;
        });
        Answer<MarkCardsCommand, bool>(async (asked, _) =>
        {
            await ChangeAsync(asked, asked.DrawId, match => match with
            {
                Cards = match.Cards.Select(card => asked.Marks.TryGetValue(card.PullId, out var state) ? card with { State = state } : card).ToArray(), UpdatedAt = Clock.Now
            });
            return true;
        });
        Does<KeepMatchCommand>(asked => ChangeAsync(asked, asked.DrawId, match =>
        {
            var marks = match.Cards.ToDictionary(card => card.PullId, card => card.State);
            return match with { Plan = asked.Draw.Plan, UpdatedAt = Clock.Now, Cards = CardsOf(asked.Draw).Select(card => card with { State = marks.GetValueOrDefault(card.PullId, card.State) }).ToArray() };
        }));
        Does<EditMatchCommand>(asked => ChangeAsync(asked, asked.DrawId, match => match with { Name = asked.Name, WhosPlaying = asked.WhosPlaying }, alsoWhenDone: true));
        Does<EndMatchCommand>(asked => ChangeAsync(asked, asked.DrawId, match => match with { DoneAt = Clock.Now }));
        Does<RestoreMatchCommand>(asked => ChangeAsync(asked, asked.DrawId, match => match with { DoneAt = null, UpdatedAt = asked.TakesBackTheEnd ? match.UpdatedAt : Clock.Now }, alsoWhenDone: true));
        Does<PutBackMatchCommand>(async asked =>
        {
            Sent.Add(asked);
            await ArriveAsync();
            Lie(asked.Match);
        });
    }

    protected Guid Tournament { get; } = Guid.NewGuid();

    protected List<SavedRandomizerSettings> Rounds { get; } = [];

    protected ulong? Channel { get; set; }

    protected List<IBaseRequest> Sent { get; } = [];

    protected int Reads { get; private set; }

    protected TaskCompletionSource? Line { get; set; }

    protected Exception? Refusal { get; set; }

    protected string[] Said => JSInterop.Invocations["PIU.toast"].Select(shown => JsonSerializer.SerializeToElement(shown.Arguments[1]).GetProperty("Words").GetString()!).ToArray();

    protected string[] Steps => JSInterop.Invocations.Where(call => call.Identifier is "go" or "leave" or "turn").Select(call => $"{call.Identifier} {((string)call.Arguments[0]!).Replace($"/Tournament/{Tournament}", "").Replace("/Match/", "")}").ToArray();

    protected void Holds(TournamentRole? role)
    {
        SignIn();
        _role = role;
    }

    protected DrawDto AMatch(string name, string cards = Finals, string? who = null, double drawn = 10, double? changed = null, double? ended = null, MixEnum mix = MixEnum.Phoenix2, string? filter = "level >= S20", params (int Card, DrawCardState Is)[] marks)
    {
        var match = AKept(mix, filter, cards.Split(", "));
        match = match with
        {
            TournamentId = Tournament, Name = name, WhosPlaying = who, CreatedAt = Clock.Now.AddMinutes(-drawn), UpdatedAt = Clock.Now.AddMinutes(-(changed ?? drawn)), DoneAt = ended is { } ago ? Clock.Now.AddMinutes(-ago) : null,
            Cards = match.Cards.Select((card, i) => card with { State = marks.FirstOrDefault(mark => mark.Card == i).Is }).ToArray()
        };
        return _kept[match.Slug] = match;
    }

    protected DrawDto Now(DrawDto match) => _kept[match.Slug];

    protected bool IsThere(DrawDto match) => _kept.ContainsKey(match.Slug);

    protected DrawDto? Newest => _kept.Values.MaxBy(match => match.CreatedAt);

    protected async Task ElsewhereAsync(DrawDto match, Func<DrawDto, DrawDto>? change)
    {
        if (change == null) _kept.Remove(match.Slug);
        else _kept[match.Slug] = change(_kept.GetValueOrDefault(match.Slug) ?? match);
        await TellAsync(match);
    }

    protected Task MarkedElsewhereAsync(DrawDto match, int card, DrawCardState state) => ElsewhereAsync(match, now => now with
    {
        Cards = now.Cards.Select((one, i) => i == card ? one with { State = state } : one).ToArray(), UpdatedAt = Clock.Now
    });

    protected IRenderedComponent<TheTournament> Open(string at = "")
    {
        Address($"/Tournament/{Tournament}{at}");
        var page = RenderComponent<TheTournament>(p => p.Add(t => t.TournamentId, Tournament).Add(t => t.Name, "Bumble Bee Brawl"));
        page.WaitForState(() => page.FindAll(".rz-tour > .piu-page > .in > .piu-loading").Count == 0);
        return page;
    }

    protected string TitleOf(IRenderedFragment page) => page.FindComponent<Microsoft.AspNetCore.Components.Web.PageTitle>().Instance.ChildContent is { } title ? Render(title).Markup : "";

    protected string OpenedAt(IRenderedFragment page)
    {
        page.WaitForAssertion(() => Assert.NotEmpty(JSInterop.Invocations["open"]));
        return (string)JSInterop.Invocations["open"].Last().Arguments[2]!;
    }

    protected static string At(DrawDto match) => $"/Match/{match.Slug}";

    protected static string[] MatchesOn(IRenderedFragment page) => page.FindAll(".rz-one").Select(match => match.QuerySelector(".rz-name")!.TextContent + (match.HasAttribute("data-large") ? " (large)" : "") + (match.HasAttribute("data-news") ? " (new)" : "")).ToArray();

    protected static string[] DoneOn(IRenderedFragment page) => page.FindAll(".piu-fold").Where(fold => fold.QuerySelector("summary")!.TextContent.StartsWith("Done")).SelectMany(fold => fold.QuerySelectorAll(".title")).Select(row => row.TextContent).ToArray();

    protected static string SaysOf(IRenderedFragment page, string match) => string.Join(' ', page.FindAll(".rz-one").Single(one => one.QuerySelector(".rz-name")!.TextContent == match).QuerySelector(".rz-last")!.Children
        .Select(part => part.TagName == "TIME" ? part.GetAttribute("datetime") : part.TextContent).Where(words => !string.IsNullOrEmpty(words)));

    protected static string[] CardsIn(IRenderedFragment page, string match) => page.FindAll(".rz-one").Single(one => one.QuerySelector(".rz-name")!.TextContent == match).QuerySelectorAll(".piu-drawn")
        .Select(card => card.QuerySelector(".song")!.TextContent + (card.GetAttribute("data-fate") is { } fate ? $" ({fate})" : "")).ToArray();

    protected static Task PressAsync(IRenderedFragment page, string what, Func<IElement, bool>? which = null) =>
        page.InvokeAsync(() => page.FindAll(what).First(which ?? (_ => true)).ClickAsync(new MouseEventArgs()));

    protected static Task PressTheMatchAsync(IRenderedFragment page, string match) => PressAsync(page, ".rz-one .rz-open", one => one.QuerySelector(".rz-name")!.TextContent == match);

    protected static Task PressInTheBarAsync(IRenderedFragment page, string words) => PressAsync(page, ".rz-bar button", button => button.TextContent.Trim() == words);

    protected new Task PressInTheMatchAsync(IRenderedFragment page, string words) => page.InvokeAsync(() => base.PressInTheMatchAsync(page, words));

    protected new Task PickAsync(IRenderedFragment page, string mode) => page.InvokeAsync(() => base.PickAsync(page, mode));

    protected new Task OpenMenuAsync(IRenderedFragment page, int card, string act) => page.InvokeAsync(() => base.OpenMenuAsync(page, card, act));

    protected new Task DrawAsync(IRenderedFragment page) => page.InvokeAsync(() => PressDrawAsync(page));

    protected new Task StrokeAsync(IRenderedFragment page, string levels) => page.InvokeAsync(() => base.StrokeAsync(page, levels));

    protected new Task TurnAsync(IRenderedFragment page, string dialog, bool isOpen) => page.InvokeAsync(() => base.TurnAsync(page, dialog, isOpen));

    protected static bool OffersInTheBar(IRenderedFragment page, string words) => page.FindAll(".rz-bar button").Any(button => button.TextContent.Trim() == words);

    protected async Task PickARoundAsync(IRenderedFragment page, string round)
    {
        await TurnAsync(page, NewMatch.Name, true);
        await PressAsync(page, $"#{NewMatch.Name} button.title", row => row.TextContent == round);
    }

    protected async Task UndoAsync()
    {
        var shown = JSInterop.Invocations["PIU.toast"][^1];
        var presses = shown.Arguments[0]!.GetType().GetProperty("Value")!.GetValue(shown.Arguments[0])!;
        await Renderer.Dispatcher.InvokeAsync(() => (Task)presses.GetType().GetMethod("PutBack")!.Invoke(presses, [new[] { JsonSerializer.SerializeToElement(shown.Arguments[1]).GetProperty("Act").GetInt32() }])!);
    }

    protected static SavedRandomizerSettings ARound(string name, string filter, int cards, MixEnum mix = MixEnum.Phoenix2) =>
        new(name, new RandomSettings(), mix, DrawPlan.From([DrawBucket.From(1, cards, filter)]));

    private int RoundAt(Name name) => Rounds.FindIndex(round => round.SettingsName == name);

    private async Task<T> Read<T>(T kept)
    {
        Reads++;
        await Task.Yield();
        return kept;
    }

    private Task ArriveAsync()
    {
        if (Refusal != null) throw Refusal;
        return Line?.Task ?? Task.CompletedTask;
    }

    private async Task<DrawDto> FindAsync(IBaseRequest asked, Guid id)
    {
        Sent.Add(asked);
        await ArriveAsync();
        return _kept.Values.FirstOrDefault(match => match.Id == id) ?? throw new RandomizerException("This draw no longer exists.");
    }

    private async Task ChangeAsync(IBaseRequest asked, Guid id, Func<DrawDto, DrawDto> change, bool alsoWhenDone = false)
    {
        var match = await FindAsync(asked, id);
        if (alsoWhenDone || match.EndedAt(Clock.Now) == null) _kept[match.Slug] = change(match);
        await TellAsync(match);
    }

    private DrawDto Lie(DrawDto match)
    {
        _kept[match.Slug] = match;
        _ = TellAsync(match);
        return match;
    }

    private Task TellAsync(DrawDto match) => new DrawUpdatedUiBridge(Services.GetRequiredService<IUiNotificationHub>()).Handle(new DrawUpdatedEvent(match.Id, match.Slug, match.TournamentId), CancellationToken.None);

    protected void Does<TCommand>(Func<TCommand, Task> handle) where TCommand : IRequest =>
        Mediator.Setup(m => m.Send(It.IsAny<TCommand>(), It.IsAny<CancellationToken>())).Returns((IRequest asked, CancellationToken _) => handle((TCommand)asked));

    private static DrawCardDto[] CardsOf(OpenDraw draw) => draw.Cards.Select((card, i) => new DrawCardDto(card.Id, card.ChartId, i + 1, card.State, card.Bucket, card.IsKept)).ToArray();
}
