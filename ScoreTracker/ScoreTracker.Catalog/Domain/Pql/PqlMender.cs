using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlMender(PqlContext context)
{
    private const int Most = 3;

    public IReadOnlyList<PqlHelpMend> Mend(string text, PqlProblem problem, PqlProposal proposal)
    {
        var source = context.Read(text).Source!;
        var all = proposal.Fixes.Select(fix => (fix.Out, Mend: context.Mend(
            fix.Words == null ? PqlMendWords.TakeItOut : PqlMendWords.Itself, fix.Words ?? "",
            fix.Out is { } place ? PqlPhrases.Drop(source, place) : PqlWriter.Apply(text, fix.Edits)))).ToArray();
        var better = all.Where(each => each.Out == null).Select(each => each.Mend).ToArray();
        if (problem.Mistake.Kind == FilterMistakeKind.NoSuchField)
        {
            better = better.Where(mend => !problem.HasAValueBehindIt || mend.Count != null).ToArray();
            if (better.Any(mend => mend.Count > 0)) better = better.Where(mend => mend.Count > 0).ToArray();
        }

        return (better.Length > 0 ? better : all.Where(each => each.Out != null).Select(each => each.Mend))
            .DistinctBy(mend => mend.Text).Take(Most).ToArray();
    }
}
