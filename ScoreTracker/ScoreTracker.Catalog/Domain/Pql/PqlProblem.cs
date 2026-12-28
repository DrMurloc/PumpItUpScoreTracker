using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed record PqlFix(string? Words, IReadOnlyList<PqlEdit> Edits)
{
    public PqlPlace? Out { get; init; }

    public static PqlFix TakeOut(int from, int to)
    {
        return new PqlFix(null, []) { Out = new PqlPlace(from, to) };
    }

    public static PqlFix Cut(int from, int to)
    {
        return new PqlFix(null, [new PqlEdit(from, to, "")]);
    }
}

internal sealed record PqlProposal(PqlHelpLine Says, IReadOnlyList<PqlFix> Fixes);

internal sealed class PqlProblem(FilterMistake mistake, Func<PqlMeanings, PqlProposal> propose)
{
    private readonly List<Func<PqlFix, PqlFix>> _reshapes = [];

    public FilterMistake Mistake { get; } = mistake;

    public bool StopsTooEarly { get; init; }

    public bool HasAValueBehindIt { get; init; }

    public void Reshape(Func<PqlFix, PqlFix> reshape)
    {
        _reshapes.Add(reshape);
    }

    public PqlProposal Propose(PqlMeanings meanings)
    {
        var proposal = propose(meanings);
        return proposal with
        {
            Fixes = proposal.Fixes.Select(fix => _reshapes.Aggregate(fix, (now, reshape) => reshape(now))).ToArray()
        };
    }
}
