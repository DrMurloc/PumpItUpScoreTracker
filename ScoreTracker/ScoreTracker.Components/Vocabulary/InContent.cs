#pragma warning disable BL0006
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;

namespace ScoreTracker.Components;

internal static class InContent
{
    public static bool StartsWith<T>(RenderFragment? content) where T : IComponent =>
        FramesOf(content).FirstOrDefault(frame => frame.FrameType is RenderTreeFrameType.Component or RenderTreeFrameType.Element) is { FrameType: RenderTreeFrameType.Component } first
        && first.ComponentType == typeof(T);

    public static bool IsEmpty(RenderFragment? content) => FramesOf(content).All(frame => frame.FrameType switch
    {
        RenderTreeFrameType.Text => string.IsNullOrWhiteSpace(frame.TextContent),
        RenderTreeFrameType.Markup => string.IsNullOrWhiteSpace(frame.MarkupContent),
        RenderTreeFrameType.Region => true,
        _ => false
    });

    public static object? SettingOf<T>(RenderFragment? content, string setting) where T : IComponent => FramesOf(content)
        .SkipWhile(frame => frame.FrameType != RenderTreeFrameType.Component || frame.ComponentType != typeof(T)).Skip(1).TakeWhile(frame => frame.FrameType == RenderTreeFrameType.Attribute)
        .Where(frame => frame.AttributeName == setting).Select(frame => frame.AttributeValue).FirstOrDefault();

    public static int LettersOf(RenderFragment? content) => FramesOf(content).Sum(frame => frame.FrameType switch
    {
        RenderTreeFrameType.Text => frame.TextContent.Length,
        RenderTreeFrameType.Markup => LettersOf(frame.MarkupContent),
        _ => 0
    });

    private static int LettersOf(string html)
    {
        var (letters, inTag) = (0, false);
        foreach (var letter in html)
        {
            if (letter == '<') inTag = true;
            if (!inTag) letters++;
            if (letter == '>') inTag = false;
        }

        return letters;
    }

    private static RenderTreeFrame[] FramesOf(RenderFragment? content)
    {
        if (content == null) return [];
        using var builder = new RenderTreeBuilder();
        content(builder);
        var frames = builder.GetFrames();
        return frames.Array.AsSpan(0, frames.Count).ToArray();
    }
}
