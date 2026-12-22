using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Models;

public sealed record Chart(Guid Id, MixEnum OriginalMix, Song Song, ChartType Type, DifficultyLevel Level, MixEnum Mix,
    Name? StepArtist,
    int? NoteCount,
    LegacySlot? Slot = null,
    int? PlayerCountOverride = null,
    VersionStamp? AddedIn = null,
    VersionStamp? Debut = null,
    bool IsGhost = false)
{
    public bool IsDebut => Mix == OriginalMix;

    public string DifficultyString => $"{Type.GetShortHand()}{Level}";

    public string DifficultyDisplay => Slot != null ? $"{Slot.Value.GetName()} {Level}" : DifficultyString;

    public int PlayerCount => PlayerCountOverride ?? (Type == ChartType.CoOp ? Level : 1);
}