using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record SessionsAnswers(User Player, bool IsYours, PlayerSkyline Skyline)
{
    public SkylineSession? Shown { get; private init; }

    public IReadOnlyList<ScoreHighlightRecord> Highlights { get; private init; } = [];

    public bool IsBeingWorkedOut { get; private init; }

    public bool IsUndone { get; private init; }

    public IReadOnlyList<SkylineNumber> Numbers => Shown == null ? []
        : !IsBeingWorkedOut ? Skyline.NumbersAfter(Shown)
        : Shown.At > 0 ? Skyline.NumbersAfter(Skyline.Sessions[Shown.At - 1]) : [];

    public DateTimeOffset? BoardOf => Highlights.Max(highlight => highlight.Detail?.OfficialAsOf);

    public static async Task<SessionsAnswers?> ReadAsync(Guid player, Guid? linked, MixEnum inView, User? reader, DateTimeOffset now, IMediator mediator)
    {
        var whose = mediator.Send(new GetUserByIdQuery(player));
        var skyline = await FindAsync(player, linked, inView, mediator);
        if (await whose is not { } user || !user.IsPublic && reader?.Id != user.Id) return null;

        var answers = new SessionsAnswers(user, reader?.Id == user.Id, skyline);
        if (skyline.Latest is not { } latest) return answers;

        var asked = linked is { } id ? skyline.Holding(id) : null;
        return await answers.ShowAsync(asked ?? latest, now, mediator) with { IsUndone = linked != null && asked == null };
    }

    public async Task<SessionsAnswers> ShowAsync(SkylineSession session, DateTimeOffset now, IMediator mediator)
    {
        var highlights = session.StoredIds.Count == 0 ? [] : (await mediator.Send(new GetScoreHighlightsForSessionsQuery(Player.Id, session.StoredIds))).ToArray();
        return this with
        {
            Shown = session,
            Highlights = highlights,
            IsBeingWorkedOut = session.StoredIds.Count > 0 && highlights.Length == 0 && !Skyline.MilestonesOf(session).Any() && await JustCameInAsync(session, now, mediator),
            IsUndone = false
        };
    }

    private async Task<bool> JustCameInAsync(SkylineSession session, DateTimeOffset now, IMediator mediator) =>
        (await mediator.Send(new GetScoreSessionsQuery(Player.Id))).Any(stored => session.StoredIds.Contains(stored.Id) && !stored.IsAwaitingClose && now - stored.LastActivityAt < ScoreBatchPolicy.WorkExpectedWithin);

    private static async Task<PlayerSkyline> FindAsync(Guid player, Guid? linked, MixEnum inView, IMediator mediator)
    {
        var holding = linked is { } id ? (await mediator.Send(new GetScoreSessionsQuery(player))).FirstOrDefault(stored => stored.Id == id) : null;
        var skyline = await ReadAsync(player, holding?.Mix ?? inView, mediator);
        if (skyline.Latest != null) return skyline;

        var newest = (await mediator.Send(new GetRecentSessionsQuery(player, PageSize: 1))).Groups.FirstOrDefault();
        return newest == null ? skyline : await ReadAsync(player, newest.Mix, mediator);
    }

    private static async Task<PlayerSkyline> ReadAsync(Guid player, MixEnum mix, IMediator mediator)
    {
        var history = mediator.Send(new GetSessionHistoryQuery(player, mix));
        var charts = mediator.Send(new GetChartsQuery(mix));
        if (!mix.HasPumbility()) return new PlayerSkyline(mix, await history, (await charts).ToDictionary(chart => chart.Id), []);

        var milestones = mediator.Send(new GetPlayerMilestonesQuery(player, mix, DateTimeOffset.MinValue, DateTimeOffset.MaxValue));
        var today = mediator.Send(new GetPlayerStatsQuery(player, mix));
        return new PlayerSkyline(mix, await history, (await charts).ToDictionary(chart => chart.Id), await milestones, await today);
    }
}
