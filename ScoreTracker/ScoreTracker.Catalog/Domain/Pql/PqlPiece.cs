namespace ScoreTracker.Catalog.Domain.Pql;

internal enum PqlPieceKind
{
    Word,
    Number,
    Time,
    Day,
    Text,
    Sign,
    Ampersand,
    Dash,
    Open,
    Close,
    Comma,
    Semicolon,
    Dot,
    Plus,
    Hash,
    Other
}

internal sealed record PqlPiece(PqlPieceKind Kind, int From, int To, string Written)
{
    public string Word => Kind == PqlPieceKind.Word ? Written : "";

    public string Text { get; init; } = "";

    public bool IsNeat { get; init; } = true;

    public bool IsStillOpen { get; init; }

    public bool? JoinsWithAnd => Kind switch
    {
        PqlPieceKind.Ampersand => Written[0] == '&',
        PqlPieceKind.Word when Written == PqlJoin.And => true,
        PqlPieceKind.Word when Written == PqlJoin.Or => false,
        _ => null
    };

    public bool IsAJoiner => JoinsWithAnd != null;

    public bool EndsACondition => Kind == PqlPieceKind.Close || IsAJoiner;
}
