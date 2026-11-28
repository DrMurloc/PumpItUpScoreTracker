namespace ScoreTracker.PlayerProgress.Contracts;

[Flags]
public enum HighlightFlags
{
    None = 0,

    PumbilityTop50 = 1,

    TitleProgress = 2,

    ScoreQuality90 = 4,

    FolderCompletion90 = 8,

    CompetitiveImprover = 16,

    FolderDebut = 32,

    OfficialBoardPlacement = 64,

    HardmodeTop50 = 128
}
