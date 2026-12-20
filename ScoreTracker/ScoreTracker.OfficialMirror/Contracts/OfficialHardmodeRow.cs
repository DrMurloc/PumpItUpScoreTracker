namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record OfficialHardmodeRow(int Place, OfficialPlayerRecord Player, double Hardmode,
    int Held);
