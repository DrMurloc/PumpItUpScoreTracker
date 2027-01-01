using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartComments.Contracts.Queries;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Records;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.Seasons.Contracts.Queries;
using ScoreTracker.Translations.Contracts;
using ScoreTracker.Translations.Contracts.Queries;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public sealed record Waiting(string Button, string Words, string Due, string? Why = null);

public sealed record WhatIsKnown
{
    private const string MissedBySeason = "season-backfill";
    private const string WhatASeasonMissed = "Count what the new season missed";

    private static readonly TimeSpan SaidBefore = TimeSpan.FromDays(2);

    public BoardsUpkeepRecord? Boards { get; private init; }

    public IReadOnlyList<SeasonRecord>? Seasons { get; private init; }

    public TranslationSummaryRecord? Translations { get; private init; }

    private ChartsUpkeepRecord? Charts { get; init; }

    public IReadOnlyList<ToolHealthRecord> Tools { get; private init; } = [];

    private int ReportedComments { get; init; }

    public static async Task<WhatIsKnown> ReadAsync(IMediator mediator, AdminPart? only = null)
    {
        var boards = IsAsked(AdminParts.Boards) ? mediator.Send(new GetBoardsUpkeepQuery()) : null;
        var charts = IsAsked(AdminParts.Charts) ? mediator.Send(new GetChartsUpkeepQuery()) : null;
        var seasons = IsAsked(AdminParts.Ratings) ? mediator.Send(new GetSeasonsQuery()) : null;
        var tools = IsAsked(AdminParts.Tools) ? mediator.Send(new GetToolHealthQuery(only != null)) : null;
        var comments = IsAsked(AdminParts.Players) ? mediator.Send(new GetSiteReportedCommentCountQuery()) : null;
        var translations = IsAsked(AdminParts.Players) ? mediator.Send(new GetTranslationSummaryQuery()) : null;
        return new WhatIsKnown
        {
            Boards = boards == null ? null : await boards,
            Charts = charts == null ? null : await charts,
            Seasons = seasons == null ? null : await seasons,
            Tools = tools == null ? [] : await tools,
            ReportedComments = comments == null ? 0 : await comments,
            Translations = translations == null ? null : await translations
        };

        bool IsAsked(AdminPart part) => only == null || only == part;
    }

    public IReadOnlyList<Waiting> In(AdminPart part, AdminRuns runs, DateTimeOffset now)
    {
        (AdminPart Part, Waiting? It)[] all =
        [
            (AdminParts.Boards, Some(Boards?.Renames, "renames", "{0} player may have a new tag", "{0} players may have a new tag")),
            (AdminParts.Boards, Some(Boards?.MissingCharts, "missing-charts", "{0} chart the import couldn’t find", "{0} charts the import couldn’t find")),
            (AdminParts.Boards, Some(Boards?.RunsToFinish, "official-finish", "A week failed at its last step", "{0} weeks failed at their last step")),
            (AdminParts.Charts, Charts?.Out is { } patch ? new Waiting(AdminParts.Charts.NewPatch!.Id, $"{patch.Version} is out: {TroubleWords.Times(patch.Songs, "song")}", "Out") : null),
            .. (Charts?.Waiting ?? []).Select(patch => (AdminParts.Charts, Some(patch.Songs, AdminParts.Charts.NewPatch!.Id, $"{{0}} song of {patch.Version} waits for you", $"{{0}} songs of {patch.Version} wait for you"))),
            (AdminParts.Charts, Some(Charts?.NamesWithoutAChart, "piucenter-bind", "{0} name without a chart", "{0} names without a chart")),
            (AdminParts.Ratings, TheSeason(runs, now)),
            (AdminParts.Tools, Some(Tools.Count(tool => tool.Visibility == ToolVisibility.PendingApproval), "tool-approve", "{0} tool to approve", "{0} tools to approve")),
            (AdminParts.Players, Some(ReportedComments, "comments", "{0} reported comment", "{0} reported comments")),
            (AdminParts.Players, Some(Translations?.Failed, "translate-retry", "{0} failed translation", "{0} failed translations"))
        ];
        return all.Where(each => each.Part == part).Select(each => each.It).OfType<Waiting>().ToArray();
    }

    private static Waiting? Some(int? count, string button, string one, string many) =>
        count is null or 0 ? null : new Waiting(button, string.Format(count == 1 ? one : many, count), $"{count} waiting");

    private Waiting? TheSeason(AdminRuns runs, DateTimeOffset now)
    {
        if (Seasons?.MaxBy(season => season.StartsAt) is not { } season) return null;
        if (now >= season.EndsAt - SaidBefore)
        {
            var end = season.EndsAt.AddSeconds(1);
            var opens = AdminParts.Ratings.JobOf(AdminParts.OpensTheSeason)!.Schedule.NextAfter(now > end ? now : end);
            var after = $"After {Eastern.Clock(opens)} {Eastern.OnItsDay(opens, now)}";
            return new Waiting(MissedBySeason, $"{after}: a press", after,
                $"{season.Name} {(now > end ? $"ended {Eastern.When(end, now)}" : $"ends {Eastern.Soon(end, now)}")}, and the next season opens {Eastern.Soon(opens, now)}. Scores imported in between count for neither.");
        }

        var lastPress = runs.LastOf(AdminParts.Ratings.Buttons.Single(button => button.Id == MissedBySeason).OldName)?.Run;
        return lastPress is { Broke: false } && lastPress.BeganAt > season.StartsAt
            ? null
            : new Waiting(MissedBySeason, WhatASeasonMissed, "Waiting", $"{season.Name} began {Eastern.Day(DateOnly.FromDateTime(season.StartsAt.DateTime))}. Scores imported on that day before it was opened count for no season yet.");
    }
}
