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
    private const int ChartsOrSongsToAPage = 24;
    private const int PeopleToAPage = 48;

    private static readonly PlayersCharts Nobodys = new(new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>(),
        new HashSet<Guid>(), new HashSet<Guid>());

    public IReadOnlyList<MixEnum> Mixes => Asked.LookingAt(Mix);

    public bool IsOfSeveral => Mixes.Count > 1;

    public SongsElsewhere? Elsewhere { get; init; }

    public Listed Of => Asked.Of;

    public int PerPage => PerPageOf(Of);

    public ChartListPage Charts => (ChartListPage)Page;

    public SongListPage Songs => (SongListPage)Page;

    public PeopleListPage People => (PeopleListPage)Page;

    public IEnumerable<Chart> ChartsThere => Page switch
    {
        PeopleListPage => [],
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
        return new ShownList(mix, reader, asked, page, await TheirsAsync(mediator, asked.Of, asked.LookingAt(mix), reader, until));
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
        return Theirs.StatesOf(chart);
    }

    public bool IsAllAlike => Reader == null || Charts.Ids.Select(chart => StatesOf(chart).FirstOrDefault()).Distinct().Take(2).Count() == 1;

    private static async Task<PlayersCharts> TheirsAsync(IMediator mediator, Listed of, IReadOnlyList<MixEnum> mixes, Guid? reader, CancellationToken until)
    {
        return reader is { } player && ListHead.HasLooks(of) ? await mediator.Send(new GetPlayersChartsQuery(mixes, player), until) : Nobodys;
    }

    private static async Task<(ChartListAddress Asked, ListPage Page)> PageOfAsync(IMediator mediator, MixEnum mix, Guid? reader,
        ChartListQuestion question, CancellationToken until)
    {
        var asked = question.Address;
        ListPage page = asked.Of switch
        {
            Listed.Charts => await ChartsAsync(mediator, SaidIn(new GetChartListQuery(asked.LookingAt(mix), reader) { Sort = asked.SortInUse }, question), until),
            Listed.Songs => await mediator.Send(SaidIn(new GetSongListQuery(asked.LookingAt(mix), reader, mix) { Sort = asked.SongSortInUse }, question), until),
            _ => await mediator.Send(SaidIn(new GetPeopleListQuery(asked.Of, asked.LookingAt(mix), reader) { Sort = asked.PeopleSortInUse }, question), until)
        };
        return (question.FilterIsFrom == null ? asked : asked with { Filter = page.Filter, FilterIsFrom = null }, page);
    }

    private static async Task<ListPage> ChartsAsync(IMediator mediator, GetChartListQuery question, CancellationToken until)
    {
        var page = await mediator.Send(question, until);
        return question.UserId == null ? page with { Ids = [] } : page;
    }

    private static int PerPageOf(Listed list)
    {
        return ListHead.HasLooks(list) ? ChartsOrSongsToAPage : PeopleToAPage;
    }

    private static T SaidIn<T>(T query, ChartListQuestion question) where T : ListQuestion
    {
        var asked = question.Address;
        return (T)((ListQuestion)query with
        {
            Text = asked.Text, Filter = asked.Filter, FilterIsFrom = question.FilterIsFrom, IsTurnedRound = asked.IsTurnedRound,
            Page = asked.Page, PageSize = PerPageOf(asked.Of)
        });
    }
}

public static class PlayersStates
{
    public static IReadOnlyCollection<ChartState> StatesOf(this PlayersCharts theirs, Guid chart)
    {
        return States().ToArray();

        IEnumerable<ChartState> States()
        {
            if (theirs.ToDo.Contains(chart)) yield return ChartState.ToDo;
            if (theirs.InTheirTop50.Contains(chart)) yield return ChartState.Top50;
            if (theirs.Passed.Contains(chart)) yield return ChartState.Passed;
            if (theirs.PassedOnSomeMix.Contains(chart) && !theirs.Passed.Contains(chart)) yield return ChartState.PassedElsewhere;
            if (theirs.Played.Contains(chart) && !theirs.Passed.Contains(chart)) yield return ChartState.Played;
        }
    }
}
