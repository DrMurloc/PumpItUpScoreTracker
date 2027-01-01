using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.ChartList;

public sealed record ShownList(MixEnum Mix, Guid? Reader, ChartListAddress Asked, ChartListPage Page, PlayersCharts Theirs)
{
    public const int PerPage = 24;

    private static readonly PlayersCharts Nobodys = new(new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>(),
        new HashSet<Guid>(), new HashSet<Guid>());

    public static async Task<ShownList> ReadAsync(IMediator mediator, MixEnum mix, Guid? reader, ChartListAddress asked)
    {
        var page = await PageOfAsync(mediator, mix, reader, asked);
        return new ShownList(mix, reader, asked, page, await TheirsAsync(mediator, mix, reader));
    }

    public async Task<ShownList> AskAsync(IMediator mediator, ChartListAddress asked)
    {
        return this with { Asked = asked, Page = await PageOfAsync(mediator, Mix, Reader, asked) };
    }

    public Task<ShownList> AgainAsync(IMediator mediator)
    {
        return ReadAsync(mediator, Mix, Reader, Asked);
    }

    public ShownList WithToDo(Guid chart, bool isOn)
    {
        var toDo = Theirs.ToDo.ToHashSet();
        if (isOn) toDo.Add(chart);
        else toDo.Remove(chart);
        return this with { Theirs = Theirs with { ToDo = toDo } };
    }

    public IReadOnlyCollection<ChartState> StatesOf(Guid chart)
    {
        return States(chart).ToArray();
    }

    public bool IsAllAlike => Reader == null || Page.Ids.Select(chart => States(chart).FirstOrDefault()).Distinct().Take(2).Count() == 1;

    private IEnumerable<ChartState> States(Guid chart)
    {
        if (Theirs.ToDo.Contains(chart)) yield return ChartState.ToDo;
        if (Theirs.InTheirTop50.Contains(chart)) yield return ChartState.Top50;
        if (Theirs.Passed.Contains(chart)) yield return ChartState.Passed;
        if (Theirs.PassedOnSomeMix.Contains(chart) && !Theirs.Passed.Contains(chart)) yield return ChartState.PassedElsewhere;
        if (Theirs.Played.Contains(chart) && !Theirs.Passed.Contains(chart)) yield return ChartState.Played;
    }

    private static async Task<PlayersCharts> TheirsAsync(IMediator mediator, MixEnum mix, Guid? reader)
    {
        return reader is { } player ? await mediator.Send(new GetPlayersChartsQuery(mix, player)) : Nobodys;
    }

    private static async Task<ChartListPage> PageOfAsync(IMediator mediator, MixEnum mix, Guid? reader, ChartListAddress asked)
    {
        var page = await mediator.Send(new GetChartListQuery(mix, reader)
        {
            Text = asked.Text, Filter = asked.Filter, Sort = asked.Sort, IsTurnedRound = asked.IsTurnedRound,
            Page = asked.Page, PageSize = PerPage
        });
        return reader == null ? page with { Ids = [] } : page;
    }
}
