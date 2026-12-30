using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Storybook;
using ScoreTracker.Storybook.Frame;

namespace ScoreTracker.Tests.Components.Storybook;

public sealed record DrawnPage(string Markup, IReadOnlyList<DrawnExample> Examples, IReadOnlyList<string> Shows, int Playgrounds, IReadOnlyList<(string Name, string Value)> Attributes)
{
    public static DrawnPage Of(IRenderedComponent<StoryFrame> page)
    {
        var parts = new HtmlParser().ParseDocument(page.Markup).All;
        var codes = new Queue<string>(parts.Where(part => part.Matches(".ex > .code > [data-pane=razor] code")).Select(code => code.TextContent));
        var examples = page.FindComponents<Example>().Select(example => new DrawnExample(example.Instance.Of, example.Instance.NoCode ? null : codes.Dequeue())).ToArray();
        var files = examples.Select(example => ExampleFile.TextOf(example.Of)).Concat(page.FindComponents<Snippet>().Select(snippet => ExampleFile.TextOf(snippet.Instance.Of)));
        var states = page.FindComponents<State>().SelectMany(state => state.FindComponents<ComponentBase>()).Select(drawn => $"<{Settings.NameOf(drawn.Instance.GetType())} />");
        return new DrawnPage(page.Markup, examples, files.Concat(states).ToArray(), page.FindComponents<Play>().Count,
            parts.SelectMany(part => part.Attributes).Select(each => (each.Name, each.Value)).ToArray());
    }
}

public sealed record DrawnExample(Type Of, string? Code);
