namespace ScoreTracker.Components;

[Says("Somebody as they’re shown: the page fills it, and leaves out what the reader may not see.")]
public sealed record PlayerCard([property: Says("As they write it.")] string Name)
{
    [Says("The address of their picture. Without one it’s the first letter of the name.")]
    public string? Picture { get; init; }

    [Says("Their country, as the site’s list has it: “Brazil”. Read aloud after the name.")]
    public string? Country { get; init; }

    [Says("The address of that country’s flag, from the same list.")]
    public string? Flag { get; init; }

    [Says("Their page.")]
    public string? Href { get; init; }

    [Says("They keep their page to themselves. Then they’re only a name, and nothing says why.")]
    public bool IsPrivate { get; init; }

    [Says("The account is gone. The name says “Someone who left”.")]
    public bool HasLeft { get; init; }
}
