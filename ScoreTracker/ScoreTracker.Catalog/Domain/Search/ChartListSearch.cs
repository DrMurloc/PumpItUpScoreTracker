using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Pql;

namespace ScoreTracker.Catalog.Domain.Search;

internal sealed class ChartListSearch
{
    private readonly PqlContext _context;
    private readonly PqlNode? _finished;
    private readonly PqlChartSet? _typed;

    public ChartListSearch(PqlContext context, string filter, PqlChartSet? typed)
    {
        (_context, _typed) = (context, typed?.And(context.All));
        var read = context.Read(filter);
        IsWhole = read.IsFine;
        Written = IsWhole ? read.Kept : PqlWriter.Write(PqlTree.WithoutTheUnread(read.Tree));
        var finished = context.Read(Written).Tree;
        LeftOut = PqlTree.ConditionsOf(finished).Where(condition => context.LeavesOutThePlayer && condition.Field.AboutThePlayer)
            .Select(condition => new LeftOutOfAFilter(condition.Field.Name, PqlWriter.Write(condition))).ToArray();
        _finished = context.WhatCounts(finished);
        Found = IsWhole || finished != null ? context.Find(_finished).And(Among) : Among.Without(Among);
    }

    public string Written { get; }

    public bool IsWhole { get; }

    public IReadOnlyList<LeftOutOfAFilter> LeftOut { get; }

    public PqlChartSet Found { get; }

    public IReadOnlyList<PqlHelpCondition> Conditions
    {
        get
        {
            var on = QuickFilter.OfferedFor(_context).Where(each => each.IsIn(_context, Written)).ToArray();
            return new PqlOptions(_context, Written).Conditions(Among, part => on.Any(quick => quick.Says(_context, part)));
        }
    }

    public int? CountWithoutText => _typed == null ? null : _context.Find(_finished).Count;

    public IReadOnlyList<ChartListQuickFilter> QuickFilters
    {
        get
        {
            var offered = QuickFilter.OfferedFor(_context).ToArray();
            var on = offered.Where(each => each.IsIn(_context, Written)).ToArray();
            var pictured = new HashSet<string>(StringComparer.Ordinal);
            return offered.Select(each =>
            {
                var isOn = on.Contains(each);
                var without = on.Where(other => other.IsInsteadOf(each)).Append(each)
                    .Aggregate(Written, (left, other) => other.TakenOutOf(_context, left));
                var with = PqlPhrases.Join(_context, without, each.Filter);
                var found = _context.FindTheFinishedPart(isOn ? Written : with).And(Among);
                return new ChartListQuickFilter(each.Kind, isOn ? without : with, isOn, found.Count,
                    _context.Mixes.HardestFirst(found).Select(chart => _context.Mixes.Charts[chart].Chart.Song)
                        .Where(song => pictured.Add(song.Name)).Take(3).ToArray())
                {
                    Version = each.Version, MixBefore = each.MixBefore
                };
            }).ToArray();
        }
    }

    private PqlChartSet Among => _typed ?? _context.All;
}
