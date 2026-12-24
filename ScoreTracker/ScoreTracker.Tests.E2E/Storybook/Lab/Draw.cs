using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

internal static class Draw
{
    public static RenderFragment All(params RenderFragment[] parts) => builder =>
    {
        foreach (var part in parts) builder.AddContent(0, part);
    };

    public static RenderFragment Html(string html) => builder => builder.AddMarkupContent(0, html);

    public static RenderFragment Words(object words) => builder => builder.AddContent(0, words);

    public static RenderFragment Box(string html, RenderFragment inside) => builder =>
    {
        var name = html.Split(' ')[0];
        builder.OpenElement(0, name);
        foreach (var attribute in html.Split(' ').Skip(1).Select(each => each.Split('='))) builder.AddAttribute(1, attribute[0], attribute.ElementAtOrDefault(1) ?? "");
        builder.AddContent(2, inside);
        builder.CloseElement();
    };

    public static RenderFragment Part<T>(params (string Setting, object? Value)[] settings) where T : IComponent => builder =>
    {
        builder.OpenComponent<T>(0);
        foreach (var (setting, value) in settings) builder.AddComponentParameter(1, setting, value);
        builder.CloseComponent();
    };

    public static RenderFragment Live<T>(params (string Setting, object? Value)[] settings) where T : IComponent => builder =>
    {
        builder.OpenComponent<T>(0);
        foreach (var (setting, value) in settings) builder.AddComponentParameter(1, setting, value);
        builder.AddComponentRenderMode(new Microsoft.AspNetCore.Components.Web.InteractiveServerRenderMode(prerender: false));
        builder.CloseComponent();
    };
}
