using System.Text.RegularExpressions;
using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public sealed partial record CrashReason(string Words, string WhatToDo, string SeeWords, string SeeHref)
{
    private static readonly CrashReason TheDatabase = new("The database took longer than 30 s", "Nothing is wrong with the work itself. Run it again once the database has been quiet for an hour.",
        "See the database", AdminParts.TheDatabase);

    private static readonly CrashReason AChart = new("A chart it didn’t know",
        "A score points at a chart the list didn’t have. The error has the chart’s id: look it up. If it was added or moved lately, clear the chart cache and run this again.",
        "To the chart cache", $"{AdminParts.Charts.Href}?do=clear-cache");

    private static readonly CrashReason ARestart = new("A restart cut it off", "The site started anew while it ran, and what was running then is lost. Run it again.", "The site", AdminParts.Site.Href);

    private static readonly CrashReason ARestartOfTheSiteAlone = new(ARestart.Words, "Nothing to do: GitHub goes on without the site, and what it makes loads by itself, at 20 minutes past the hour.", "To its step charts", $"{AdminParts.Charts.Href}?do=step-charts");

    public static async Task<Func<RunRecord, CrashReason>> ReadAsync(IMediator mediator, IEnumerable<RunRecord> runs)
    {
        var missed = runs.Select(run => MissedBy(run.WhatStoppedIt)).OfType<Guid>().Distinct().ToArray();
        var charts = missed.Length == 0 ? new HashSet<Guid>() : await mediator.Send(new GetKnownChartIdsQuery(missed));
        return run => Of(run, charts);
    }

    private static CrashReason Of(RunRecord run, IReadOnlySet<Guid> charts)
    {
        if (run is { Outcome: RunOutcome.CutShort, Name: AdminParts.WorksStepChartsOut }) return ARestartOfTheSiteAlone;
        if (run.Outcome == RunOutcome.CutShort || run.WhatStoppedIt is not { } error) return ARestart;
        if (run.CrashedOnTheDatabase) return TheDatabase;
        if (MissedBy(error) is { } missed && charts.Contains(missed)) return AChart;
        var firstLine = error.Message.ReplaceLineEndings("\n").Split('\n')[0].Trim().TrimEnd('.');
        return new CrashReason(firstLine.Length > 0 ? firstLine : error.Kind, "Read the error below.", "The site", AdminParts.Site.Href);
    }

    private static Guid? MissedBy(RunErrorRecord? error)
    {
        return error?.Kind == typeof(KeyNotFoundException).FullName && AnId().Match(error!.Message) is { Success: true } id ? Guid.Parse(id.Value) : null;
    }

    [GeneratedRegex(@"[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}")]
    private static partial Regex AnId();
}
