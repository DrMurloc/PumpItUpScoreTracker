using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.Tests.E2E.Storybook.Lab;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public abstract class SitePart : LabPart
{
    protected static readonly RenderFragment HidesAsTheSiteDoes = Draw.Html("<style>[hidden] { display: none !important }</style>");

    protected static RenderFragment All(params RenderFragment?[] parts) => builder =>
    {
        for (var at = 0; at < parts.Length; at++) builder.AddContent(at, parts[at]);
    };

    protected static RenderFragment Element(string name, RenderFragment? inside = null, object? key = null, params (string Name, object? Value)[] attributes) => builder =>
    {
        builder.OpenElement(0, name);
        foreach (var (attribute, value) in attributes) builder.AddAttribute(1, attribute, value);
        if (key != null) builder.SetKey(key);
        builder.AddContent(2, inside);
        builder.CloseElement();
    };

    protected RenderFragment Press(string words, Action what, params (string Setting, object? Value)[] more) => Press(words, Does(what), more);

    protected RenderFragment Press(string words, Func<Task> what, params (string Setting, object? Value)[] more) => Press(words, Does(what), more);

    protected EventCallback Does(Action what) => EventCallback.Factory.Create(this, what);

    protected EventCallback Does(Func<Task> what) => EventCallback.Factory.Create(this, what);

    protected EventCallback<T> Hears<T>(Action<T> what) => EventCallback.Factory.Create(this, what);

    private static RenderFragment Press(string words, EventCallback does, (string Setting, object? Value)[] more) => Draw.Part<Button>([("OnClick", does), ("ChildContent", Draw.Words(words)), .. more]);
}
