using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web.Components.ChartComments;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class UnknownLinks : SitePart
{
    private static readonly CommentSpan[] Body = [CommentSpan.OfText("Read "), new(CommentSpanKind.Link, "this", "https://stepcharts.example.net/x")];

    private int _times;
    private string? _asked;

    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, All(Drawn,
        Element("p", Draw.Part<CommentTextView>(("Body", Body), ("OnUntrustedLink", Hears<string?>(url => (_asked, _times) = (url, _times + 1)))), attributes: ("id", "comment")),
        Element("p", Draw.Words($"{_asked} {_times}"), attributes: ("id", "asked"))));
}
