namespace ScoreTracker.Components;

[Says("A piece of what somebody wrote: text with its line breaks, or an address in it. All of it is shown as text, never as markup.")]
public sealed record CommentPart([property: Says("The text. For an address, the address as it was written.")] string Words)
{
    [Says("Makes it a link to this address.")]
    public string? Href { get; init; }

    [Says("The site knows where it leads, so it opens at once. Any other is marked, and asks first.")]
    public bool IsTrusted { get; init; }

    internal static string TextOf(IEnumerable<CommentPart> parts) => string.Concat(parts.Select(part => part.Words));
}
