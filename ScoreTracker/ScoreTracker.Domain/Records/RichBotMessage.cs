namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record RichBotMessage(
    RichBotSection? Header,
    IReadOnlyList<IRichBotBlock> Blocks,
    string? Footer,
    uint? AccentColor,
    IReadOnlyList<RichBotLink> Links);

public interface IRichBotBlock
{
}

[ExcludeFromCodeCoverage]
public sealed record RichBotText(string Markdown) : IRichBotBlock;

[ExcludeFromCodeCoverage]
public sealed record RichBotSection(string Markdown, Uri? Thumbnail) : IRichBotBlock;

[ExcludeFromCodeCoverage]
public sealed record RichBotDivider : IRichBotBlock;

[ExcludeFromCodeCoverage]
public sealed record RichBotLink(string Label, Uri Url);
