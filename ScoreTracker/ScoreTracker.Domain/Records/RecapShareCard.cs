namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record RecapShareCard(string Name, RecapShareCard.Face Player, string Edition, string Label,
    RecapShareCard.Sign LabelSign)
{
    public const char LineMayEnd = '\u200b';

    public bool IsOnTheStage { get; init; }

    public Row? First { get; init; }

    public Row? Second { get; init; }

    [ExcludeFromCodeCoverage]
    public sealed record Face(Picture? Picture, string Initial, int Hue);

    [ExcludeFromCodeCoverage]
    public sealed record Picture(string Url, string? Otherwise = null);

    [ExcludeFromCodeCoverage]
    public sealed record Sign(string Art, double Left, double Top, double Right, double Bottom);

    [ExcludeFromCodeCoverage]
    public sealed record Badge(Picture Song, double Left, double Top, double Width, double Height);

    [ExcludeFromCodeCoverage]
    public sealed record Row(string Name, string Line)
    {
        public bool IsInGold { get; init; }

        public Badge? Badge { get; init; }

        public Sign? Sign { get; init; }

        public Picture? Ball { get; init; }

        public string? BallGlowHex { get; init; }

        public string? Number { get; init; }
    }
}
