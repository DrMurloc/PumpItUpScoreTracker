namespace ScoreTracker.ChartComments.Contracts;

[ExcludeFromCodeCoverage]
public sealed record CommentSpan(CommentSpanKind Kind, string Text, string? Url = null, bool IsTrusted = false)
{
    public static CommentSpan OfText(string text)
    {
        return new CommentSpan(CommentSpanKind.Text, text);
    }

    public static CommentSpan OfLink(string url, bool isTrusted)
    {
        return new CommentSpan(CommentSpanKind.Link, url, url, isTrusted);
    }

    public static readonly CommentSpan Break = new(CommentSpanKind.LineBreak, string.Empty);
}

public enum CommentSpanKind
{
    Text,
    Link,

    LineBreak
}
