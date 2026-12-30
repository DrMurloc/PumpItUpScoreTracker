namespace ScoreTracker.Components;

[Flags]
public enum CommentRights
{
    None = 0,
    Like = 1,
    Answer = 2,
    Edit = 4,
    Delete = 8,
    Report = 16,
    Remove = 32
}
