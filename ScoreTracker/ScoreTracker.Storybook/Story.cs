using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Storybook;

public sealed record Story(string Name, string Title, Type Page, string Group, string? Sub = null)
{
    public string Lede { get; init; } = "";

    public string OtherWords { get; init; } = "";

    public IReadOnlyList<Type> Components { get; init; } = [];

    public IReadOnlyList<Type> Records { get; init; } = [];

    public IReadOnlyList<Settings> Classes { get; init; } = [];

    public WorksWith WorksWith { get; init; }

    public Playground? Playground { get; init; }

    public RenderFragment? Picture { get; init; }

    public int PictureWidth { get; init; } = 300;

    public string Href => $"/Components/{Name}".TrimEnd('/');
}

public enum WorksWith
{
    PlainHtml,
    TheBrowser,
    TheScript,
    TheConnection
}
