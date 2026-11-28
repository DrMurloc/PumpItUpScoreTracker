using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Services;

public static class PhoenixComboSolver
{
    public static int? MaxComboFor(JudgementCounts? judgements, PhoenixScore? score, int? chartNoteCount,
        bool isBroken)
    {
        if (judgements == null || score == null) return null;

        var total = judgements.NoteCount;
        var notes = chartNoteCount ?? (isBroken ? null : total);
        if (notes == null || total <= 0 || total != notes.Value) return null;

        var judged = .995 * (judgements.Perfects
                             + .6 * judgements.Greats
                             + .2 * judgements.Goods
                             + .1 * judgements.Bads);
        var combo = 200.0 * ((int)score.Value * (double)total / 1_000_000.0 - judged);
        var rounded = (int)Math.Round(combo, MidpointRounding.AwayFromZero);

        return rounded < 0 || rounded > total ? null : rounded;
    }

    public static JudgementCounts? WithMaxCombo(JudgementCounts? judgements, PhoenixScore? score,
        int? chartNoteCount, bool isBroken)
    {
        return judgements == null
            ? null
            : judgements with { MaxCombo = MaxComboFor(judgements, score, chartNoteCount, isBroken) };
    }
}
