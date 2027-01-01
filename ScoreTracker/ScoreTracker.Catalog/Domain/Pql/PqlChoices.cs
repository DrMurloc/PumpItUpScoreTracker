using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed record PqlChoice(string Pql, PqlNode Means, bool IsOn, PqlNode? Becomes)
{
    public PqlNode WhatItFinds => IsOn || Becomes == null ? Means : Becomes;
}

internal sealed record PqlChoices(FilterPart Part, FilterKind Kind, IReadOnlyList<PqlNode> Own,
    IReadOnlyList<PqlChoice> All, bool SayItAll)
{
    public static PqlChoices Several(FilterPart part, FilterKind kind, PqlField field, IReadOnlyList<PqlNode> own,
        IEnumerable<PqlValue> offered)
    {
        var picked = own is [var only] && PqlTree.Bare(only) is PqlCondition { Op: PqlOp.Is or PqlOp.In } list
            ? list.Values
            : [];
        var all = offered.Select(value =>
        {
            var isOn = picked.Any(other => AreTheSame(value, other));
            var left = isOn ? picked.Where(other => !AreTheSame(value, other)).ToArray() : [..picked, value];
            var alone = new PqlCondition(field, PqlOp.Is, [value]);
            return new PqlChoice(PqlWriter.Write(alone), alone, isOn, left.Length switch
            {
                0 => null,
                1 => new PqlCondition(field, PqlOp.Is, left),
                _ => new PqlCondition(field, PqlOp.In, left)
            });
        }).ToArray();
        return new PqlChoices(part, kind, own, all, picked.Count > 0 && all.Count(choice => choice.IsOn) == picked.Count);
    }

    public static PqlChoices One(FilterPart part, FilterKind kind, IReadOnlyList<PqlNode> own,
        IEnumerable<PqlCondition> offered)
    {
        var on = own is [var only] ? PqlTree.Bare(only) as PqlCondition : null;
        var all = offered.Select(condition =>
        {
            var isOn = on != null && AreTheSame(on, condition);
            return new PqlChoice(PqlWriter.Write(condition), condition, isOn, isOn ? null : condition);
        }).ToArray();
        return new PqlChoices(part, kind, own, all, all.Any(choice => choice.IsOn));
    }

    public static PqlChoices YesThenNo(FilterPart part, FilterKind kind, IReadOnlyList<PqlNode> own, PqlCondition yes,
        PqlCondition no)
    {
        var on = own is [var only] ? PqlTree.Bare(only) as PqlCondition : null;
        var choice = on == null ? new PqlChoice(PqlWriter.Write(yes), yes, IsOn: false, yes)
            : on.Op.LeavesOut() ? new PqlChoice(PqlWriter.Write(yes), no, IsOn: true, null)
            : new PqlChoice(PqlWriter.Write(yes), yes, IsOn: true, no);
        return new PqlChoices(part, kind, own, [choice], on != null);
    }

    public static PqlChoices YourScores(IReadOnlyList<PqlNode> own)
    {
        var said = own.Select(part => Answer((PqlCondition)PqlTree.Bare(part))).ToHashSet();
        var all = new[] { [(PqlFields.Passed, true)], [(PqlFields.Passed, false)],
            [(PqlFields.Played, true), (PqlFields.Passed, false)], new[] { (Field: PqlFields.Played, Yes: false) } }.Select(answers =>
        {
            var asks = answers.Select(answer => YesOrNo(answer.Field, answer.Yes)).ToArray();
            PqlNode means = asks is [var one] ? one : new PqlGroup(asks, [new PqlJoin(true, default)]);
            var isOn = said.SetEquals(answers);
            return new PqlChoice(PqlWriter.Write(means), means, isOn, isOn ? null : means);
        }).ToArray();
        return new PqlChoices(FilterPart.YourScores, FilterKind.YourScores, own, all, all.Any(choice => choice.IsOn));
    }

    public static PqlCondition YesOrNo(PqlField field, bool yes)
    {
        return new PqlCondition(field, PqlOp.Is, [new PqlValue(PqlAtom.Of(yes ? PqlFields.Yes : PqlFields.No))]);
    }

    private static (PqlField Field, bool Yes) Answer(PqlCondition condition)
    {
        return (condition.Field, condition.Values[0].First.Name == PqlFields.Yes != condition.Op.LeavesOut());
    }

    private static bool AreTheSame(PqlCondition one, PqlCondition other)
    {
        if (one.Field.Kind == PqlKind.YesNo) return Answer(one) == Answer(other);
        return one.Values is [var value] && other.Values is [var asked] && AreTheSame(value, asked) &&
               AskedAlike(one.Op) == AskedAlike(other.Op);
    }

    private static PqlOp AskedAlike(PqlOp op)
    {
        return op switch
        {
            PqlOp.In => PqlOp.Is,
            PqlOp.NotIn => PqlOp.IsNot,
            _ => op
        };
    }

    private static bool AreTheSame(PqlValue one, PqlValue other)
    {
        return one.IsNone == other.IsNone && one.IsASpan == other.IsASpan && AreTheSame(one.First, other.First) &&
               (!one.IsASpan || AreTheSame(one.Last!.Value, other.Last!.Value));
    }

    private static bool AreTheSame(PqlAtom one, PqlAtom other)
    {
        return one.Level == other.Level && one.Number == other.Number &&
               PqlText.Same(one.Name ?? "") == PqlText.Same(other.Name ?? "");
    }
}
