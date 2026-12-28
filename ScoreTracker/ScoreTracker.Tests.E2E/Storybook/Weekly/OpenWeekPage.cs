using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Storybook;
using ScoreTracker.Tests.E2E.Storybook.Panel;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.Weekly;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Navigation;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Domain;

namespace ScoreTracker.Tests.E2E.Storybook.Weekly;

[Route("/OpenWeek")]
public sealed class OpenWeekPage : ComponentBase
{
    public const int PlayersOfTheMonth = 178;

    private const int YourPlaceInTheMonth = 34;
    private const string Home = "United States";

    private const string WhatBlazorHears = """
        <script>window.stepsHeard = 0; addEventListener('popstate', () => { stepsHeard += 1; });</script>
        """;

    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;
    private static readonly DateTimeOffset[] Finished = [.. Enumerable.Range(1, 9).Select(at => new DateTimeOffset(2026, 12, 21, 5, 0, 0, TimeSpan.Zero).AddDays(-7 * at))];

    private static readonly string[] Crews = ["Example Crew", "Second Crew", "Third Crew", "Fourth Crew", "Fifth Crew", "Sixth Crew"];

    private static readonly string[] WithBestsFromBefore = ["d25", "s22", "s21", "s16", "s14"];

    private static readonly (User Player, WeekAcquaintance As, string[] Crews)[] FromBefore = Enumerable.Range(0, 14).Select(at =>
    {
        var crews = Crews.Where((_, crew) => at % (crew + 2) == 0).ToArray();
        var card = SampleRanking.All.Where(entry => entry.Mark == PlayerMark.None).Skip(700 + at).First().Player;
        return (PlayerOf(card with { IsPrivate = at == 6 }), new WeekAcquaintance(at % 5 == 1, crews.Length > 0, at % 3 == 2 || (crews.Length == 0 && at % 5 != 1)), crews);
    }).ToArray();

    private readonly Dictionary<Guid, (WeekAcquaintance As, string[] Crews)> _known = [];

    private PanelModel _model = null!;

    public static IReadOnlyList<string> NamesFromBefore(string group) => FromBefore.Where(each => group switch
    {
        "Everyone" or "People you know" => true,
        "Rivals" => each.As.IsRival,
        Home => each.As.IsFromYourCountry,
        _ => each.Crews.Contains(group)
    }).Select(each => each.Player.Name.ToString()).ToArray();

    [CascadingParameter]
    private HttpContext Http { get; set; } = null!;

    [Inject]
    private PanelModelFactory Factory { get; set; } = null!;

    [Inject]
    private ICurrentUserAccessor CurrentUser { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        var mix = MadeUpSite.MixOf(Http.Request.Query["mix"]);
        _model = await Factory.BuildAsync(new ShellViewModel(CurrentUser.IsLoggedIn, CurrentUser.IsLoggedIn ? CurrentUser.User.Id : null,
            CurrentUser.User.ProfileImage.ToString(), mix, mix, false, [], Http.Request.Path, $"{Http.Request.Path}{Http.Request.QueryString}"));
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var mix = _model.Shell.CurrentMix;
        builder.AddMarkupContent(0, SiteAround.Head(mix, "Weekly Charts"));
        builder.OpenComponent<PanelShell>(1);
        builder.AddComponentParameter(2, nameof(PanelShell.Model), _model);
        builder.CloseComponent();
        builder.AddMarkupContent(3, """<main class="shell-main"><div class="mud-container mud-container-maxwidth-lg">""");
        builder.OpenComponent<WeekPage>(4);
        builder.AddComponentParameter(5, nameof(WeekPage.Week), Asks("undrawn") ? new WeekView([]) : AsItHappened(InGroups(Asks("week") ? FinishedOn(mix) : WeekOn(mix))));
        builder.AddComponentParameter(6, nameof(WeekPage.Mix), mix);
        builder.AddComponentParameter(7, nameof(WeekPage.Theme), mix);
        builder.AddComponentParameter(8, nameof(WeekPage.Now), Now);
        builder.AddComponentParameter(9, nameof(WeekPage.Reader), CurrentUser.IsLoggedIn ? CurrentUser.User with { Country = Home } : null);
        builder.AddComponentParameter(10, nameof(WeekPage.Asked), (string?)Http.Request.Query["chart"]);
        builder.AddComponentParameter(11, nameof(WeekPage.Crowd), (string?)Http.Request.Query["who"]);
        builder.AddComponentParameter(12, nameof(WeekPage.Community), (string?)Http.Request.Query["community"]);
        builder.AddComponentParameter(18, nameof(WeekPage.Tab), (string?)Http.Request.Query["tab"]);
        builder.AddComponentParameter(19, nameof(WeekPage.OfTheMonth), (string?)Http.Request.Query["type"]);
        builder.AddComponentParameter(20, nameof(WeekPage.Recorded), (string?)Http.Request.Query["recorded"]);
        builder.AddComponentParameter(23, nameof(WeekPage.IsMaintainer), Asks("maintains"));
        builder.AddComponentParameter(13, nameof(WeekPage.Flags), new Dictionary<Name, Uri> { [Home] = new(SamplePlayers.FlagOf(Home)) });
        builder.AddComponentParameter(24, nameof(WeekPage.Glow), new DifficultyGlowEnds(ThatGlow(BubbleGlow.Rare), ThatGlow(BubbleGlow.Held)));
        builder.CloseComponent();
        builder.AddMarkupContent(14, "</div></main>");
        if (Asks("connects"))
        {
            builder.OpenComponent<NotYetFeatured>(15);
            builder.AddComponentParameter(16, nameof(NotYetFeatured.Mix), mix);
            builder.AddComponentRenderMode(new InteractiveServerRenderMode(prerender: false));
            builder.CloseComponent();
            builder.OpenComponent<RecordAScore>(21);
            builder.AddComponentParameter(22, nameof(RecordAScore.Mix), mix);
            builder.AddComponentParameter(23, nameof(RecordAScore.Theme), mix);
            builder.AddComponentRenderMode(new InteractiveServerRenderMode(prerender: false));
            builder.CloseComponent();
        }

        builder.AddMarkupContent(17, SiteAround.Foot(Http, WhatBlazorHears));
    }

    private DateTimeOffset YourImport => Now.AddHours(Asks("idle") ? -75 : -9);

    private static HashSet<Guid> ThatGlow(BubbleGlow glow) => SampleWeek.Keys.Where(key => key.Glow == glow).Select(key => key.Chart.Id).ToHashSet();

    private bool Asks(string what) => Http.Request.Query.ContainsKey(what);

    private WeekView WeekOn(MixEnum mix)
    {
        var boards = KeysOn(mix).Select(key => BoardOf(key, mix)).ToArray();
        if (Asks("tallest")) boards[0] = boards[0] with { Chart = boards[0].Chart with { Level = 29 } };
        if (Asks("knows")) foreach (var (player, known, crews) in FromBefore) _known[player.Id] = (known, crews);
        return new WeekView(boards.Select(board => WithBests(board, _known.ContainsKey)).ToArray(), Now.AddMinutes(12 * 60 + 46.5), boards.Single(board => board.Rows.Count == 17).Chart.Id) { FinishedWeeks = Finished, Daily = Asks("stepless") ? null : StepOn(mix), Month = MonthOn(mix) };
    }

    private WeekView FinishedOn(MixEnum mix)
    {
        var boards = KeysOn(mix).Select(key => BoardOf(key, mix)).Where(board => board.Rows.Count > 0).Select(board => board with
        {
            Rows = board.Rows.Select(row => row with { ScoreSetAt = null, IsImported = false }).ToArray(), Yours = board.Yours == null ? null : new WeekStanding(board.Yours.Place)
        }).ToArray();
        return new WeekView(boards, OpensOn: boards.Single(board => board.Rows.Count == 17).Chart.Id) { FinishedWeeks = Finished, FinishedOn = Finished[1], Month = MonthOn(mix) };
    }

    private MonthView MonthOn(MixEnum mix)
    {
        var charts = KeysOn(mix).Select(key => key.Chart).Where(chart => chart.Type != ChartType.CoOp).Take(5).Append(SampleCharts.NineteenFifty).Select(chart => chart with { Mix = mix }).ToArray();
        var players = SampleRanking.All.Where(entry => entry.Mark == PlayerMark.None).Skip(1_200).Take(PlayersOfTheMonth).Select((entry, at) => at == YourPlaceInTheMonth - 1 && CurrentUser.IsLoggedIn ? CurrentUser.User : PlayerOf(entry.Player with { IsPrivate = at % 23 == 7 })).ToArray();
        foreach (var (player, at) in players.Select((player, at) => (player, at)).Where(each => each.player.Id != CurrentUser.User.Id))
        {
            var crews = Crews.Where((_, crew) => at % (3 * crew + 5) == 2).ToArray();
            if (Asks("knows") && (at % 21 == 4 || crews.Length > 0 || at % 9 == 3)) _known[player.Id] = (new WeekAcquaintance(at % 21 == 4, crews.Length > 0, at % 9 == 3), crews);
        }

        var types = ChartTypeCategories.CategoriesFor(mix).Select(category => (ChartType?)category.TypeOn(mix)).Prepend(null);
        return new MonthView(4, 16, true, types.Select((type, at) => new MonthBoard(type, type == ChartType.CoOp ? [] : players.Where((_, place) => at == 0 || place % (at + 1) == 1).Select((player, place) => new MonthRow(place + 1, player.Id, player, 5_510.4 - place * 21.3, 24.5 - place * .04,
            charts.Take(player.Id == CurrentUser.User.Id ? charts.Length : 1 + place % 3).Select((chart, i) => new MonthlyEntry(chart.Id, 990_000 - i * 3_000, PhoenixPlate.SuperbGame, false, 340.4 - i)).ToArray())).ToArray())).ToArray(), charts.ToDictionary(chart => chart.Id));
    }

    private TodaysStep StepOn(MixEnum mix)
    {
        var last = CurrentUser.IsLoggedIn ? SampleWeek.Keys.Take(14).Select((key, at) => new PastStep(key.Chart with { Mix = mix },
            new DailyStepHistoryRecord(Now.Date.AddDays(-2 * at - 1).AddHours(5), key.Chart.Id, at == 4, at % 5 + 1, at + 5, 950_000 - at * 4_100, at == 3 ? null : PhoenixPlate.FairGame, at == 3))).ToArray() : [];
        return new TodaysStep(BoardOf(SampleWeek.Keys.Single(key => key.Daily), mix), Asks("limbo"), Now.AddHours(2.5), last);
    }

    private WeekView AsItHappened(WeekView week)
    {
        Guid? reader = CurrentUser.IsLoggedIn ? CurrentUser.User.Id : null;
        if (week.FinishedOn != null) return WhatHappened.HowItEnded(week, reader);
        var told = new WhatHappened(reader, Asks("knows") ? _known.ContainsKey : null, Now).In(week);
        return Asks("monday") ? told with { LastWeek = new LastWeeksBest(Finished[0], week.Boards[4].Chart, 2, 7) } : told;
    }

    private static IEnumerable<DeckKey> KeysOn(MixEnum mix) => mix == MixEnum.Rise ? SampleWeek.KeysOnRise : SampleWeek.Keys.Where(key => !key.Daily);

    private WeekBoard BoardOf(DeckKey key, MixEnum mix)
    {
        var rows = SampleWeek.BoardOf(key).Select((entry, at) => new WeekRow(at + 1, Guid.Empty, entry.Mark == PlayerMark.You ? CurrentUser.User : PlayerOf(entry.Player),
            entry.Score, entry.Plate, at == 3, at == 2 ? null : Now.AddHours(-9 * at - .5), at % 5 != 4)).Select(row => row with { UserId = row.Player!.Id }).Select(row => row.UserId == CurrentUser.User.Id ? row with { ScoreSetAt = YourImport.AddMinutes(-row.Place) } : row).ToArray();
        foreach (var (row, at) in rows.Select((row, at) => (row, at)).Where(each => each.row.UserId != CurrentUser.User.Id)) Meet(row.UserId, key, at);
        var yours = CurrentUser.IsLoggedIn && key.YourPlace is { } place ? new WeekStanding(place, place == 1 ? null : new NextPlace(place - 1, rows[place - 2].Score - rows[place - 1].Score + 1), place == 1 ? rows[0].Score - rows[1].Score : null) : null;
        return new WeekBoard(key.Chart with { Mix = mix }, rows, yours);
    }

    private WeekBoard WithBests(WeekBoard board, Func<Guid, bool> isKnown)
    {
        if (!CurrentUser.IsLoggedIn) return board;
        var (me, best) = (CurrentUser.User, PhoenixScore.From(964_211));
        var isOnIt = board.Rows.Any(row => row.UserId == me.Id);
        var pool = SampleWeek.Keys.Any(key => key.Chart.Id == board.Chart.Id && WithBestsFromBefore.Contains(key.Id)) ? FromBefore.Select((each, at) => new BestFromBefore(each.Player, 971_000 - at * 1_213, Now.AddDays(-20 - at * 9))) : [];
        var before = board.Rows.Count > 3 ? [] : pool.Where(each => isKnown(each.Player.Id)).Concat(isOnIt || !pool.Any() ? [] : [new BestFromBefore(me, best, Now.AddDays(-31))]).OrderByDescending(each => each.Score).ToArray();
        return board with
        {
            YourBest = isOnIt ? null : new BestStanding(best, 1 + board.Rows.Count(row => row.Score > best), true), Before = before, PlayersBefore = board.Rows.Count == 0 && before.Length == 0 ? 319 : 0
        };
    }

    private void Meet(Guid player, DeckKey key, int at)
    {
        var isKnown = at == 1 && key.Sign != PlayerMark.None;
        var crews = Crews.Where((_, crew) => (isKnown && key.Sign == PlayerMark.Community && crew == 0) || (at + 1) % (crew + 4) == 0).ToArray();
        var known = new WeekAcquaintance(isKnown && key.Sign == PlayerMark.Rival, crews.Length > 0, at % 5 == 2);
        if (known.IsRival || known.SharesACommunity || known.IsFromYourCountry) _known[player] = (known, crews);
    }

    private WeekView InGroups(WeekView week)
    {
        if (!Asks("knows")) return week;
        var groups = Crews.Select(crew => (WeekCrowd.Community, (Name?)crew, Has: (Func<Guid, bool>)(player => _known.TryGetValue(player, out var known) && known.Crews.Contains(crew))))
            .Prepend((WeekCrowd.Rivals, null, player => _known.TryGetValue(player, out var known) && known.As.IsRival))
            .Append((WeekCrowd.Country, null, player => _known.TryGetValue(player, out var known) && known.As.IsFromYourCountry)).Append((WeekCrowd.Known, null, _known.ContainsKey));
        return week with
        {
            Known = _known.ToDictionary(known => known.Key, known => known.Value.As),
            Groups = groups.Select(group =>
            {
                var boards = week.Boards.Select(board => week.FinishedOn == null ? WithBests(Among(board, group.Has), group.Has) : Among(board, group.Has)).ToArray();
                return new WeekGroup(group.Item1, group.Item2, boards, week.Daily == null ? null : Among(week.Daily.Board, group.Has), boards.FirstOrDefault(board => board.Rows.Any(row => row.UserId != CurrentUser.User.Id))?.Chart.Id)
                {
                    Month = week.Month.Boards.Select(board => board with { Rows = board.Rows.Where(row => row.UserId == CurrentUser.User.Id || group.Has(row.UserId)).Select((row, at) => row with { Place = at + 1 }).ToArray() }).ToArray()
                };
            }).ToArray()
        };
    }

    private WeekBoard Among(WeekBoard board, Func<Guid, bool> has)
    {
        var rows = board.Rows.Where(row => row.UserId == CurrentUser.User.Id || has(row.UserId)).ToArray();
        var placed = rows.Select(row => row with { Place = 1 + rows.Count(each => each.Place < row.Place) }).ToArray();
        var yours = Array.FindIndex(placed, row => row.UserId == CurrentUser.User.Id);
        return board with { Rows = placed, YourBest = null, Before = [], PlayersBefore = 0, Yours = yours < 0 ? null : new WeekStanding(yours + 1, yours == 0 ? null : new NextPlace(yours, placed[yours - 1].Score - placed[yours].Score + 1)) };
    }

    private static User PlayerOf(PlayerCard player)
    {
        return new User(Guid.NewGuid(), Name.From(player.Name), !player.IsPrivate, null, new Uri(player.Picture ?? "https://piuimages.arroweclip.se/avatars/player.png"), player.Country);
    }
}
