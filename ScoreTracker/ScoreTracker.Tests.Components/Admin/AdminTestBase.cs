using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Application.Queries;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartComments.Contracts.Queries;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Commands;
using ScoreTracker.Operations.Contracts.Queries;
using ScoreTracker.Seasons.Contracts.Queries;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Translations.Contracts;
using ScoreTracker.Translations.Contracts.Queries;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.UiNotifications;

namespace ScoreTracker.Tests.Components.Admin;

public abstract class AdminTestBase : ComponentTestBase
{
    protected static readonly DateTimeOffset Now = new(2026, 12, 24, 15, 0, 0, TimeSpan.Zero);

    protected static readonly TimeSpan Central = TimeSpan.FromHours(-5);

    protected const string ATimeout = "Execution Timeout Expired.  The timeout period elapsed prior to completion of the operation or the server is not responding.";

    private readonly Mock<IDateTimeOffsetAccessor> _clock = new();

    protected AdminTestBase()
    {
        News = new AdminNews(_clock.Object);
        Telemetry = Measured();
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Owner);
        _clock.SetupGet(c => c.Now).Returns(() => Clock);
        Services.AddSingleton(_clock.Object);
        Services.AddSingleton<IUiNotificationHub>(Hub);
        Services.AddSingleton(News);
        Answers<GetLastRunsQuery, IReadOnlyList<LastRunRecord>>(() => Runs.ToArray());
        Answers<GetStartsAndPutAwayQuery, StartsAndPutAwayRecord>(() => new StartsAndPutAwayRecord(Starts, PutAway.ToArray()));
        Mediator.Setup(m => m.Send(It.IsAny<GetTelemetryQuery>(), It.IsAny<CancellationToken>())).Returns((IRequest<TelemetryRecord?> query, CancellationToken _) =>
        {
            Asked.Add((GetTelemetryQuery)query);
            return Azure?.Invoke() ?? Task.FromResult(Telemetry);
        });
        Mediator.Setup(m => m.Send(It.IsAny<PutAwayCommand>(), It.IsAny<CancellationToken>())).Returns((PutAwayCommand put, CancellationToken _) =>
        {
            PutAway.Add(new PutAwayRecord(put.Key, Clock, put.Amount));
            return Task.CompletedTask;
        });
        Mediator.Setup(m => m.Send(It.IsAny<ShowAgainCommand>(), It.IsAny<CancellationToken>())).Returns((ShowAgainCommand show, CancellationToken _) =>
        {
            PutAway.RemoveAll(issue => show.Keys.Contains(issue.Key));
            return Task.CompletedTask;
        });
        Answers<GetRunHistoryQuery, IReadOnlyList<PastRunRecord>>(() => History);
        Answers<GetRunDaysQuery, RunDaysRecord>(() => Days);
        Answers<GetCrashesQuery, IReadOnlyList<RunRecord>>(() => Crashes);
        Answers<GetBoardsUpkeepQuery, BoardsUpkeepRecord>(() => Boards);
        Answers<GetChartsUpkeepQuery, ChartsUpkeepRecord>(() => new ChartsUpkeepRecord(Names, Patch.Found, Patch.Waiting.GroupBy(song => song.Version).Select(patch => (patch.Key, patch.Count())).ToArray()));
        Answers<GetNewPatchQuery, NewPatchRecord>(() => Patch);
        Answers<GetStepChartsQuery, StepChartsRecord>(() => Steps);
        Answers<GetSeasonsQuery, IReadOnlyList<SeasonRecord>>(() => Seasons);
        Answers<GetToolHealthQuery, IReadOnlyList<ToolHealthRecord>>(() => [.. ToolsInUse, .. Enumerable.Range(1, Tools).Select(i => Tool($"Waiting Room {i}", ToolVisibility.PendingApproval))]);
        Answers<GetSiteReportedCommentCountQuery, int>(() => Comments);
        Answers<GetTranslationSummaryQuery, TranslationSummaryRecord>(() => Translations);
        Answers<GetToolsInBriefQuery, IReadOnlyList<ToolInBriefRecord>>(() => [new("Slow Ledger", "Keeps a diary of every session.")]);
        Answers<GetImportDaysQuery, IReadOnlyList<ImportDayRecord>>(() => Imports);
        Answers<GetFeatureTogglesQuery, IReadOnlyList<FeatureToggleRecord>>(() => Features);
        Answers<GetSearchCountsQuery, IReadOnlyList<SearchCountRecord>>(() => [new SearchCountRecord(true, 412, 57, 23), new SearchCountRecord(false, 98, 11, 4)]);
        Answers<GetKnownChartIdsQuery, IReadOnlySet<Guid>>(() => KnownCharts);
        Mediator.Setup(m => m.Send(It.IsAny<PressCommand>(), It.IsAny<CancellationToken>()))
            .Callback((IRequest<Guid> press, CancellationToken _) => Pressed.Add((PressCommand)press)).ReturnsAsync(() => PressedRun);
        this.RenderInteractive();
    }

    protected UiNotificationHub Hub { get; } = new();

    protected AdminNews News { get; }

    protected DateTimeOffset Clock { get; set; } = Now;

    protected List<LastRunRecord> Runs { get; } = [];

    protected List<PressCommand> Pressed { get; } = [];

    protected Guid PressedRun { get; } = Guid.NewGuid();

    protected IReadOnlyList<SiteStartRecord> Starts { get; set; } = [];

    protected List<PutAwayRecord> PutAway { get; } = [];

    protected TelemetryRecord? Telemetry { get; set; }

    protected Func<Task<TelemetryRecord?>>? Azure { get; set; }

    protected List<GetTelemetryQuery> Asked { get; } = [];

    protected List<ToolHealthRecord> ToolsInUse { get; } = [];

    protected IReadOnlyList<PastRunRecord> History { get; set; } = [];

    protected RunDaysRecord Days { get; set; } = new(null, []);

    protected IReadOnlyList<RunRecord> Crashes { get; set; } = [];

    protected BoardsUpkeepRecord Boards { get; set; } = new(0, 0, 0, null);

    protected int Names { get; set; }

    protected NewPatchRecord Patch { get; set; } = new(new PatchInBrief("1.04.0", new DateOnly(2026, 12, 23), 10, 90), true, null, null);

    protected StepChartsRecord Steps { get; set; } = new(new StepChartsInBrief("1.04.0", 0, 0, 90), true);

    protected int Tools { get; set; }

    protected int Comments { get; set; }

    protected TranslationSummaryRecord Translations { get; set; } = new(0, 0, 0.26m, 30m, Now.AddDays(-1));

    protected IReadOnlyList<SeasonRecord> Seasons { get; set; } = [];

    protected IReadOnlyList<ImportDayRecord> Imports { get; set; } = [new ImportDayRecord(new DateOnly(2026, 12, 24), 0, 0, 0, 0)];

    protected IReadOnlyList<FeatureToggleRecord> Features { get; set; } = [];

    protected IReadOnlySet<Guid> KnownCharts { get; set; } = new HashSet<Guid>();

    protected static ToolHealthRecord Tool(string name, ToolVisibility visibility = ToolVisibility.Public, WebhookMode mode = WebhookMode.None, int players = 0, Func<int, ToolDayRecord>? day = null)
    {
        var today = new DateOnly(2026, 12, 24);
        return new ToolHealthRecord(Guid.NewGuid(), name, visibility, mode, players, Enumerable.Range(0, 14).Select(i => (day?.Invoke(13 - i) ?? new ToolDayRecord(today, 0, 0, 0, 0, null)) with { Day = today.AddDays(i - 13) }).ToArray());
    }

    protected static ToolDayRecord Sent(int sent, int lost = 0, int timedOut = 0, int calls = 0, double? slowest = null) => new(default, sent, lost, timedOut, calls, slowest is { } seconds ? TimeSpan.FromSeconds(seconds) : null);

    protected static TelemetryRecord Measured(Func<int, SiteHourRecord, SiteHourRecord>? site = null, Func<RemoteServer, int, ServerHourRecord, ServerHourRecord>? server = null, int hours = 24, DateTimeOffset? at = null)
    {
        var start = at ?? Now;
        return new TelemetryRecord(
            Enumerable.Range(0, hours).Select(ago => new SiteHourRecord(start.AddHours(-ago), 0, TimeSpan.FromMilliseconds(320), 0, 22, 1.8)).Select((hour, ago) => site?.Invoke(ago, hour) ?? hour).ToArray(),
            Enum.GetValues<RemoteServer>().SelectMany(each => Enumerable.Range(0, 24).Select(ago => new ServerHourRecord(each, start.AddHours(-ago), 40, 0, TimeSpan.FromSeconds(1.2))).Select((hour, ago) => server?.Invoke(each, ago, hour) ?? hour)).ToArray(),
            [], [], [], []) { Logged = new LoggedRecord(new Dictionary<DateTimeOffset, int>(), [], []) };
    }

    private void Answers<TQuery, TAnswer>(Func<TAnswer> answer) where TQuery : IRequest<TAnswer>
    {
        Mediator.Setup(m => m.Send(It.IsAny<TQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(answer);
    }

    protected static RunRecord Run(string name, DateTimeOffset endedAt, RunOutcome outcome = RunOutcome.Finished, RunKind kind = RunKind.Job, string? error = null, double seconds = 46, Guid? id = null)
    {
        var took = TimeSpan.FromSeconds(seconds);
        return new RunRecord(id ?? Guid.NewGuid(), name, kind, endedAt - took, endedAt, outcome, 1, took,
            error == null ? [] : [new RunErrorRecord(endedAt, "ScoreTracker.Example.ExampleConsumer", took, error == ATimeout ? "Microsoft.Data.SqlClient.SqlException" : typeof(KeyNotFoundException).FullName!, error, "   at Example()", false)], 0, 0);
    }

    protected RunRecord GivenRun(RunRecord run, int inARow = 1, DateTimeOffset? lastBrokeAt = null, bool isHidden = false)
    {
        Runs.Add(new LastRunRecord(run, run.Broke ? inARow : 0, lastBrokeAt ?? (run.Broke ? run.EndedAt : null), isHidden));
        return run;
    }

    protected static SeasonRecord Season(string name, int year, int quarter, DateTimeOffset? sealedAt = null)
    {
        var month = quarter * 3;
        return new SeasonRecord(SeasonId.From(year, quarter), name, new DateTimeOffset(year, month - 2, 1, 0, 0, 0, Central),
            new DateTimeOffset(new DateTime(year, month, DateTime.DaysInMonth(year, month), 23, 59, 59), Central), sealedAt, false);
    }

    protected IRenderedFragment Open<TPage>(string address, params (string Name, object Value)[] values) where TPage : IComponent
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        return Render(builder =>
        {
            builder.OpenComponent<TPage>(0);
            foreach (var (name, value) in values) builder.AddComponentParameter(1, name, value);
            builder.CloseComponent();
        });
    }

    protected async Task HearAsync(RunRecord run)
    {
        if (run.EndedAt != null)
        {
            Runs.RemoveAll(each => each.Run.Id == run.Id);
            GivenRun(run);
        }

        await Hub.PublishAsync(UiTopics.Runs, run);
    }

    protected static string Words(AngleSharp.Dom.IElement element)
    {
        var (said, last) = (new System.Text.StringBuilder(), (AngleSharp.Dom.INode?)null);
        foreach (var text in element.Descendants().OfType<AngleSharp.Dom.IText>())
        {
            if (last != text.Parent) said.Append(' ');
            last = text.Parent;
            said.Append(text.Data);
        }

        return string.Join(' ', said.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
