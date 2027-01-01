using MediatR;
using Microsoft.AspNetCore.Components;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Commands;
using ScoreTracker.Operations.Contracts.Queries;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.UiNotifications;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public abstract class AdminPageBase : ComponentBase, IDisposable
{
    private readonly Dictionary<Guid, RunRecord> _pressed = new();
    private readonly HashSet<Guid> _over = [];
    private readonly HashSet<string> _beingPutAway = [];
    private IReadOnlyList<LastRunRecord> _last = [];
    private (LoggedRecord? Logged, TransientIssuesRecord All)? _issues;
    private AzureAnswer _azure = AzureAnswer.IsAsked;
    private IDisposable? _news;
    private int _reads;
    private bool _isGone;

    [Inject] protected IMediator Mediator { get; set; } = null!;

    [Inject] protected IDateTimeOffsetAccessor Clock { get; set; } = null!;

    [Inject] protected AdminNews News { get; set; } = null!;

    [Inject] private IUiNotificationHub Hub { get; set; } = null!;

    protected AdminRuns? Runs { get; private set; }

    protected AzureAnswer Azure => _azure.At(Now);

    protected AdminHealth Health { get; private set; } = null!;

    protected TransientIssuesRecord Issues
    {
        get
        {
            var logged = Azure.Telemetry?.Logged;
            if (_issues is not { } known || known.Logged != logged) _issues = known = (logged, IssueRules.Gather(Now, logged, _last, Health.Troubles, PutAway));
            return known.All;
        }
    }

    protected virtual IReadOnlyList<ToolHealthRecord> Tools => [];

    protected virtual IReadOnlyList<PutAwayRecord> PutAway => [];

    protected DateTimeOffset Now => Clock.Now;

    protected abstract bool Shows(RunRecord run);

    protected abstract Task ReadMoreAsync();

    protected override async Task OnInitializedAsync()
    {
        _news = Hub.Subscribe<RunRecord>(UiTopics.Runs, run => InvokeAsync(() => HearAsync(run)));
        await Task.WhenAll(ReadAsync(), AskAzureAsync(false));
    }

    public void Dispose()
    {
        _isGone = true;
        _news?.Dispose();
    }

    public async Task PressAsync(string runName, object message)
    {
        if (Runs?.RunningOf(runName) != null) return;
        var press = new RunRecord(Guid.NewGuid(), runName, RunKind.Press, Now, null, null, 1, null, [], 0, 0);
        _pressed[press.Id] = press;
        SumUp();
        try
        {
            var id = await Mediator.Send(new PressCommand(runName, message));
            _pressed.Remove(press.Id);
            if (!_over.Contains(id)) _pressed[id] = press with { Id = id };
        }
        catch (Exception)
        {
            _pressed.Remove(press.Id);
            SumUp();
            return;
        }

        await ReadAsync();
    }

    public async Task HideAsync(Guid run)
    {
        await Mediator.Send(new HideRunCommand(run));
        await ReadAsync();
    }

    public Task PutAwayAsync(LosingTool losing) => PutAwayAsync(losing.Tool.Key, losing.Share);

    public Task PutAwayAsync(TransientIssue issue) => PutAwayAsync(issue.Key, issue.TimesItsUsualDay);

    public Task ShowAgainAsync(IReadOnlyList<LosingTool> putAway) => ShowAgainAsync(putAway.Select(each => each.Tool.Key).ToArray());

    public async Task ShowAgainAsync(IReadOnlyList<string> keys)
    {
        await Mediator.Send(new ShowAgainCommand(keys));
        await ReadAsync();
    }

    public async Task AskAzureAsync(bool again)
    {
        if (again)
        {
            _azure = AzureAnswer.IsAsked;
            Weigh();
            StateHasChanged();
        }

        try
        {
            _azure = new AzureAnswer(true, await Mediator.Send(new GetTelemetryQuery(again)));
        }
        catch (Exception)
        {
            _azure = AzureAnswer.Nothing;
        }

        if (_isGone) return;
        News.Know(_azure);
        Weigh();
        StateHasChanged();
        _ = Hub.PublishAsync(UiTopics.AdminNews, new AdminNewsChanged());
        await TakeOutWhatIsBackAsync();
    }

    protected async Task ReadAsync()
    {
        var mine = ++_reads;
        var more = ReadMoreAsync();
        var last = await Mediator.Send(new GetLastRunsQuery(Now - IssueRules.LooksBack));
        await more;
        if (mine != _reads) return;
        foreach (var each in last) _pressed.Remove(each.Run.Id);
        News.Know(last);
        await WhenReadAsync(new AdminRuns(last));
        if (mine != _reads) return;
        _last = last;
        SumUp();
        StateHasChanged();
        _ = Hub.PublishAsync(UiTopics.AdminNews, new AdminNewsChanged());
        await TakeOutWhatIsBackAsync();
    }

    protected virtual Task WhenReadAsync(AdminRuns runs) => Task.CompletedTask;

    private async Task PutAwayAsync(string key, double amount)
    {
        if (!_beingPutAway.Add(key)) return;
        try
        {
            await Mediator.Send(new PutAwayCommand(key, amount));
            await ReadAsync();
        }
        finally
        {
            _beingPutAway.Remove(key);
        }
    }

    private async Task TakeOutWhatIsBackAsync()
    {
        if (Runs == null || PutAway.Count == 0) return;
        var back = Health.NoLongerPutAway.Concat(Issues.NoLongerPutAway).ToArray();
        if (back.Length > 0) await Mediator.Send(new ShowAgainCommand(back));
    }

    private void SumUp()
    {
        Runs = new AdminRuns(_last.Concat(_pressed.Values.Select(run => new LastRunRecord(run, 0, null, false))));
        Weigh();
    }

    private void Weigh()
    {
        if (Runs is not { } runs) return;
        Health = new AdminHealth(Now, Azure, runs.Broken, Tools, PutAway);
        _issues = null;
    }

    private async Task HearAsync(RunRecord run)
    {
        if (run.EndedAt != null)
        {
            _over.Add(run.Id);
            _pressed.Remove(run.Id);
        }

        if (Runs != null && Shows(run)) await ReadAsync();
    }
}
