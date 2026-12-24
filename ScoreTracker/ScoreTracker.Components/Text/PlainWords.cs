#pragma warning disable BL0006
using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;

namespace ScoreTracker.Components;

internal static class PlainWords
{
    public static string? Of(RenderFragment? content)
    {
        if (content == null) return null;
        using var builder = new RenderTreeBuilder();
        content(builder);
        var words = new StringBuilder();
        foreach (var frame in builder.GetFrames().Array.AsSpan(0, builder.GetFrames().Count))
            switch (frame.FrameType)
            {
                case RenderTreeFrameType.Region: break;
                case RenderTreeFrameType.Text: words.Append(frame.TextContent); break;
                case RenderTreeFrameType.Markup when !frame.MarkupContent.AsSpan().ContainsAny('<', '&'):
                    words.Append(frame.MarkupContent);
                    break;
                default: return null;
            }

        return words.ToString().Trim();
    }
}
