using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.ChartList;

public sealed record ChartListQuestion(ChartListAddress Address)
{
    public IReadOnlyList<MixEnum>? FilterIsFrom => Address.FilterIsFrom;

    public ChartListQuestion Over(IReadOnlyList<MixEnum>? mixes, MixEnum inView)
    {
        var (before, after) = (Address.LookingAt(inView), mixes ?? [inView]);
        if (mixes == null == (Address.Mixes == null) && after.SequenceEqual(before)) return this;
        return new ChartListQuestion(Address.Over(mixes)).WithItsFilterFrom(FilterIsFrom ?? before, inView);
    }

    public ChartListQuestion WithItsFilterFrom(IReadOnlyList<MixEnum> mixes, MixEnum inView)
    {
        var isAtHome = string.IsNullOrWhiteSpace(Address.Filter) || mixes.SequenceEqual(Address.LookingAt(inView));
        return new ChartListQuestion(Address with { FilterIsFrom = isAtHome ? null : mixes });
    }

    public GetMixNumbersQuery? NumbersFor(Guid? reader)
    {
        return Address.Mixes == null ? null : new GetMixNumbersQuery(FilterIsFrom ?? Address.Mixes, reader) { Of = Address.Of, Text = Address.Text, Filter = Address.Filter };
    }

    public ChartListQuestion With(string? text = null, string? filter = null)
    {
        return this with { Address = Address.With(text, filter) };
    }
}
