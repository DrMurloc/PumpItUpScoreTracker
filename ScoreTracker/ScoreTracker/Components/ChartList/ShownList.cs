using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.ChartList;

public sealed record ShownList(MixEnum Mix, Guid? Reader, ChartListAddress Asked, ListPage Page, PlayersCharts Theirs)
{
    public const int PerPage = 24;

    private static readonly PlayersCharts Nobodys = new(new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>(),
        new HashSet<Guid>(), new HashSet<Guid>());

    public IReadOnlyList<MixEnum> Mixes => Asked.LookingAt(Mix);

    public bool IsOfSeveral => Mixes.Count > 1;

    public SongsElsewhere? Elsewhere { get; init; }

    public Listed Of => Asked.Of;

    public ChartListPage Charts => (ChartListPage)Page;

    public SongListPage Songs => (SongListPage)Page;

    public IEnumerable<Chart> ChartsThere => Page switch
    {
        SongListPage { Songs: var songs } => songs.SelectMany(song => song.Charts),
        _ => Charts.Charts.Select(result => result.Chart)
    };

    public IEnumerable<Chart> NextTo(Chart chart) => Page is SongListPage { Songs: var songs }
        ? songs.FirstOrDefault(song => song.Charts.Any(each => each.Id == chart.Id))?.Charts ?? [chart]
        : ChartsThere;

    public static async Task<ShownList> ReadAsync(IMediator mediator, MixEnum mix, Guid? reader, ChartListQuestion question,
        CancellationToken until = default)
    {
        var (asked, page) = await PageOfAsync(mediator, mix, reader, question, until);
        return new ShownList(mix, reader, asked, page, await TheirsAsync(mediator, asked.LookingAt(mix), reader, until));
    }

    public async Task<ShownList> AskAsync(IMediator mediator, ChartListQuestion question, CancellationToken until = default)
    {
        if (!question.Address.LookingAt(Mix).SequenceEqual(Mixes)) return await ReadAsync(mediator, Mix, Reader, question, until);
        var (asked, page) = await PageOfAsync(mediator, Mix, Reader, question, until);
        return new ShownList(Mix, Reader, asked, page, Theirs);
    }

    public ShownList WithToDo(Guid chart, bool isOn)
    {
        var toDo = Theirs.ToDo.ToHashSet();
        if (isOn) toDo.Add(chart);
        else toDo.Remove(chart);
        return this with { Theirs = Theirs with { ToDo = toDo } };
    }

    public bool NamesTheMixOf(Chart chart)
    {
        return IsOfSeveral && chart.Mix != Mix;
    }

    public IReadOnlyCollection<ChartState> StatesOf(Guid chart)
    {
        return States(chart).ToArray();
    }

    public bool IsAllAlike => Reader == null || Charts.Ids.Select(chart => States(chart).FirstOrDefault()).Distinct().Take(2).Count() == 1;

    private IEnumerable<ChartState> States(Guid chart)
    {
        if (Theirs.ToDo.Contains(chart)) yield return ChartState.ToDo;
        if (Theirs.InTheirTop50.Contains(chart)) yield return ChartState.Top50;
        if (Theirs.Passed.Contains(chart)) yield return ChartState.Passed;
        if (Theirs.PassedOnSomeMix.Contains(chart) && !Theirs.Passed.Contains(chart)) yield return ChartState.PassedElsewhere;
        if (Theirs.Played.Contains(chart) && !Theirs.Passed.Contains(chart)) yield return ChartState.Played;
    }

    private static async Task<PlayersCharts> TheirsAsync(IMediator mediator, IReadOnlyList<MixEnum> mixes, Guid? reader, CancellationToken until)
    {
        return reader is { } player ? await mediator.Send(new GetPlayersChartsQuery(mixes, player), until) : Nobodys;
    }

    private static async Task<(ChartListAddress Asked, ListPage Page)> PageOfAsync(IMediator mediator, MixEnum mix, Guid? reader,
        ChartListQuestion question, CancellationToken until)
    {
        var asked = question.Address;
        var page = asked.Of == Listed.Songs
            ? await mediator.Send(SaidIn(new GetSongListQuery(asked.LookingAt(mix), reader, mix) { Sort = asked.SongSortInUse }, question), until)
            : await ChartsAsync(mediator, SaidIn(new GetChartListQuery(asked.LookingAt(mix), reader) { Sort = asked.SortInUse }, question), until);
        return (question.FilterIsFrom == null ? asked : asked with { Filter = page.Filter, FilterIsFrom = null }, page);
    }

    private static async Task<ListPage> ChartsAsync(IMediator mediator, GetChartListQuery question, CancellationToken until)
    {
        var page = await mediator.Send(question, until);
        return question.UserId == null ? page with { Ids = [] } : page;
    }

    private static T SaidIn<T>(T query, ChartListQuestion question) where T : ListQuestion
    {
        var asked = question.Address;
        return (T)((ListQuestion)query with
        {
            Text = asked.Text, Filter = asked.Filter, FilterIsFrom = question.FilterIsFrom, IsTurnedRound = asked.IsTurnedRound,
            Page = asked.Page, PageSize = PerPage
        });
    }
}
