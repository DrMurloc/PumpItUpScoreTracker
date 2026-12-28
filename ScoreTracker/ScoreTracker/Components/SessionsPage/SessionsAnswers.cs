using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record SessionsAnswers(User Player, bool IsYours, PlayerSkyline Skyline)
{
    private static readonly IReadOnlyDictionary<Guid, int> NoScores = new Dictionary<Guid, int>();

    public DateOnly Today { get; private init; }

    public SkylineSession? Shown { get; private init; }

    public WhatItBuiltOn BuiltOn { get; private init; } = null!;

    public SessionPlays Plays { get; private init; } = SessionPlays.None;

    public bool IsBeingWorkedOut { get; private init; }

    public SkylineSession? StillBeingWorkedOut { get; private init; }

    public bool IsUndone { get; private init; }

    public HardmodeStandingRecord? Offer { get; private init; }

    private IReadOnlyDictionary<Guid, int> PhoenixBests { get; init; } = NoScores;

    public SkylineSession? NumbersAreAfter => !IsBeingWorkedOut ? Shown : Skyline.Sessions.ElementAtOrDefault(Shown!.At - 1);

    public IReadOnlyList<SkylineNumber> Numbers => NumbersAreAfter is { } session ? Skyline.NumbersAfter(session) : [];

    public DateTimeOffset? BoardOf => Skyline.BoardOf(Shown!);

    public static async Task<SessionsAnswers?> ReadAsync(Guid player, Guid? linked, MixEnum inView, User? reader, DateTimeOffset now, IMediator mediator, FeatureGate features)
    {
        var whose = mediator.Send(new GetUserByIdQuery(player));
        var settings = SettingsAsync(player, mediator);
        var skyline = await FindAsync(player, linked, inView, settings, mediator);
        if (await whose is not { } user || !user.IsPublic && reader?.Id != user.Id) return null;

        var answers = new SessionsAnswers(user, reader?.Id == user.Id, skyline) { Today = SessionDays.DayOf(now) };
        if (skyline.Latest is not { } latest) return answers;

        var asked = linked is { } id ? skyline.Holding(id) : null;
        var offer = answers.IsYours && skyline.Mix.HasHardmode() && MayBeOffered(await settings) ? HardmodeStandings.OfAsync(player, mediator, features) : null;
        var shown = await answers.ShowAsync(asked ?? latest, now, mediator, PhoenixBestsAsync(player, skyline.Mix, mediator));
        return shown with { IsUndone = linked != null && asked == null, Offer = offer == null ? null : await offer };
    }

    public Task<SessionsAnswers> ShowAsync(SkylineSession session, DateTimeOffset now, IMediator mediator) => ShowAsync(session, now, mediator, Task.FromResult(PhoenixBests));

    private async Task<SessionsAnswers> ShowAsync(SkylineSession session, DateTimeOffset now, IMediator mediator, Task<IReadOnlyDictionary<Guid, int>> phoenixBests)
    {
        var highlights = Skyline.HighlightsOf(session).ToArray();
        var isBeingWorkedOut = session.StoredIds.Count > 0 && highlights.Length == 0 && !Skyline.MilestonesOf(session).Any() && await JustCameInAsync(session, now, mediator);
        var bests = await phoenixBests;
        var plays = SessionPlays.Of(Skyline, session, highlights, bests);
        return this with
        {
            PhoenixBests = bests,
            Shown = session,
            Plays = plays,
            BuiltOn = new WhatItBuiltOn(Skyline, session, plays),
            IsBeingWorkedOut = isBeingWorkedOut,
            StillBeingWorkedOut = isBeingWorkedOut ? session : session == StillBeingWorkedOut ? null : StillBeingWorkedOut,
            IsUndone = false
        };
    }

    public WhatItBuiltOn BuiltOnIn(SkylineSession session) => new(Skyline, session, SessionPlays.Of(Skyline, session, [], PhoenixBests));

    private static bool MayBeOffered(IDictionary<string, string>? settings) => settings != null && !HardmodeOptIn.IsOn(settings) && !settings.ContainsKey(HardmodeOffer.DismissedKey);

    private static async Task<IDictionary<string, string>?> SettingsAsync(Guid player, IMediator mediator)
    {
        try
        {
            return await mediator.Send(new GetUserUiSettingsQuery(player));
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task<bool> JustCameInAsync(SkylineSession session, DateTimeOffset now, IMediator mediator) =>
        (await mediator.Send(new GetScoreSessionsQuery(Player.Id))).Any(stored => session.StoredIds.Contains(stored.Id) && !stored.IsAwaitingClose && now - stored.LastActivityAt < ScoreBatchPolicy.WorkExpectedWithin);

    private static async Task<IReadOnlyDictionary<Guid, int>> PhoenixBestsAsync(Guid player, MixEnum mix, IMediator mediator) => mix != MixEnum.Phoenix2 ? NoScores
        : (await mediator.Send(new GetPhoenixRecordsQuery(player, MixEnum.Phoenix))).Where(best => best is { IsBroken: false, Score: not null }).GroupBy(best => best.ChartId).ToDictionary(chart => chart.Key, chart => chart.Max(best => (int)best.Score!.Value));

    private static async Task<PlayerSkyline> FindAsync(Guid player, Guid? linked, MixEnum inView, Task<IDictionary<string, string>?> settings, IMediator mediator)
    {
        var holding = linked is { } id ? (await mediator.Send(new GetScoreSessionsQuery(player))).FirstOrDefault(stored => stored.Id == id) : null;
        var skyline = await ReadAsync(player, holding?.Mix ?? inView, settings, mediator);
        if (skyline.Latest != null) return skyline;

        var newest = (await mediator.Send(new GetRecentSessionsQuery(player, PageSize: 1))).Groups.FirstOrDefault();
        return newest == null ? skyline : await ReadAsync(player, newest.Mix, settings, mediator);
    }

    private static async Task<PlayerSkyline> ReadAsync(Guid player, MixEnum mix, Task<IDictionary<string, string>?> settings, IMediator mediator)
    {
        var history = mediator.Send(new GetSessionHistoryQuery(player, mix));
        var charts = mediator.Send(new GetChartsQuery(mix));
        if (!mix.HasPumbility()) return new PlayerSkyline(mix, await history, (await charts).ToDictionary(chart => chart.Id), []);

        var milestones = mediator.Send(new GetPlayerMilestonesQuery(player, mix, DateTimeOffset.MinValue, DateTimeOffset.MaxValue));
        var highlights = mediator.Send(new GetScoreHighlightsQuery(player, mix, DateTimeOffset.MinValue, DateTimeOffset.MaxValue));
        var today = mediator.Send(new GetPlayerStatsQuery(player, mix));
        var rarity = mediator.Send(new GetTitleRarityQuery(mix));
        var boards = mediator.Send(new GetPlayerBoardsQuery(player, mix));
        var showsHardmode = mix.HasHardmode() && HardmodeOptIn.IsOn(await settings);
        return new PlayerSkyline(mix, await history, (await charts).ToDictionary(chart => chart.Id), showsHardmode ? await milestones : HardmodeVisibility.Strip(await milestones), await today,
            showsHardmode ? await highlights : (await highlights).Select(HardmodeVisibility.Strip), await boards) { TitleHolders = (await rarity).Holders };
    }
}
