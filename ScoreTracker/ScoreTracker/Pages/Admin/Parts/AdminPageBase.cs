using MediatR;
using Microsoft.AspNetCore.Components;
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
    private IReadOnlyList<LastRunRecord> _last = [];
    private IDisposable? _news;
    private int _reads;

    [Inject] protected IMediator Mediator { get; set; } = null!;

    [Inject] protected IDateTimeOffsetAccessor Clock { get; set; } = null!;

    [Inject] protected AdminNews News { get; set; } = null!;

    [Inject] private IUiNotificationHub Hub { get; set; } = null!;

    protected AdminRuns? Runs { get; private set; }

    protected DateTimeOffset Now => Clock.Now;

    protected abstract bool Shows(RunRecord run);

    protected abstract Task ReadMoreAsync();

    protected override async Task OnInitializedAsync()
    {
        _news = Hub.Subscribe<RunRecord>(UiTopics.Runs, run => InvokeAsync(() => HearAsync(run)));
        await ReadAsync();
    }

    public void Dispose() => _news?.Dispose();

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

    protected async Task ReadAsync()
    {
        var mine = ++_reads;
        var more = ReadMoreAsync();
        var last = await Mediator.Send(new GetLastRunsQuery());
        await more;
        if (mine != _reads) return;
        foreach (var each in last) _pressed.Remove(each.Run.Id);
        News.Know(last);
        _last = last;
        SumUp();
        await WhenReadAsync();
        StateHasChanged();
    }

    protected virtual Task WhenReadAsync() => Task.CompletedTask;

    private void SumUp() => Runs = new AdminRuns(_last.Concat(_pressed.Values.Select(run => new LastRunRecord(run, 0, null, false))));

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
