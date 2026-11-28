using System.Diagnostics.CodeAnalysis;

namespace ScoreTracker.SharedKernel.Models;

[ExcludeFromCodeCoverage]
public sealed record JudgementCounts(int Perfects, int Greats, int Goods, int Bads, int Misses,
    int? MaxCombo = null)
{
    public int NoteCount => Perfects + Greats + Goods + Bads + Misses;
}
