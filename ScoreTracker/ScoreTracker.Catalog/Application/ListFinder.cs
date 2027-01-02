using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Application;

internal sealed class ListFinder(PqlFactReader filters, ChartNameReader names)
{
    public async Task<FoundForAList> Find(ListQuestion asked, Listed of, CancellationToken cancellationToken)
    {
        var mixes = await filters.GetMixes(asked.Mixes, cancellationToken);
        var (filter, hasOthersOn) = await Filter(asked, mixes, cancellationToken);
        var typed = await names.Find(asked.Text, mixes, of, cancellationToken);
        var context = PqlContext.OfEveryMix(mixes, await Player(asked, filter, mixes, cancellationToken), asked.UserId, cancellationToken, of, typed.People);
        var search = new ChartListSearch(context, filter, typed.Charts);
        var eachList = new Dictionary<Listed, int> { [Listed.Mixes] = Enum.GetValues<MixEnum>().Length };
        foreach (var list in Enum.GetValues<Listed>().Except(eachList.Keys.ToArray()))
        {
            var there = list == of ? typed : await names.Find(asked.Text, mixes, list, cancellationToken);
            var found = list == of || there.Charts == null ? search.Found : new ChartListSearch(context, filter, there.Charts).Found;
            eachList[list] = mixes.Count(list, found, there.People);
        }

        return new FoundForAList(mixes, search, filter, typed, eachList, asked.Page == null) { HasOtherQuickFiltersOn = hasOthersOn };
    }

    private async Task<(string Filter, bool HasOtherQuickFiltersOn)> Filter(ListQuestion asked, PqlMixes mixes, CancellationToken cancellationToken)
    {
        var filter = asked.Filter ?? "";
        if (asked.FilterIsFrom is not { } before) return (filter, false);
        var from = await filters.GetMixes(before, cancellationToken);
        var onItsWay = new FilterOnItsWay(PqlContext.OfEveryMix(from, PqlPlayer.Nobody, asked.UserId, cancellationToken), filter);
        var there = PqlContext.OfEveryMix(mixes, PqlPlayer.Nobody, asked.UserId, cancellationToken);
        var carried = onItsWay.To(there);
        return (carried, onItsWay.HasOthersOn(there, carried));
    }

    private async Task<PqlPlayer> Player(ListQuestion asked, string filter, PqlMixes mixes, CancellationToken cancellationToken)
    {
        if (asked.UserId is not { } userId) return PqlPlayer.Nobody;
        var fields = PqlQuestion.Of(new FindChartsQuery(asked.Mixes, filter, userId), mixes).Fields;
        return await filters.GetPlayer(mixes, userId, [mixes.AreSeveral ? PqlFields.PassedOn : PqlFields.Passed, ..fields], cancellationToken);
    }
}

internal sealed record FoundForAList(PqlMixes Mixes, ChartListSearch Search, string Filter, SearchedCharts Typed,
    IReadOnlyDictionary<Listed, int> EachList, bool IsAFile)
{
    public bool HasOtherQuickFiltersOn { get; init; }

    public int[] Charts { get; } = Enumerable.Range(0, Mixes.Charts.Count).Where(Search.Found.Holds).ToArray();

    public static int PageOf(ListQuestion asked, int count)
    {
        return Math.Clamp(asked.Page ?? 1, 1, Math.Max(1, (count + asked.PageSize - 1) / asked.PageSize));
    }

    public T SaidOn<T>(T page) where T : ListPage
    {
        return (T)((ListPage)page with
        {
            Filter = Filter, WrittenFilter = Search.Written, IsWhole = Search.IsWhole, LeftOut = Search.LeftOut, Meant = Typed.Meant,
            EachList = EachList, HasOtherQuickFiltersOn = HasOtherQuickFiltersOn,
            Conditions = IsAFile ? [] : Search.Conditions, CountWithoutText = IsAFile ? null : Search.CountWithoutText
        });
    }
}
