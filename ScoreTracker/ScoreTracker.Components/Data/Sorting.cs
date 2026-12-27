using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace ScoreTracker.Components;

internal sealed record Sorting(SortBy? Now, Func<SortBy, string>? Href, EventCallback<SortBy> Pressed)
{
    public bool IsPossible => Href != null || Pressed.HasDelegate;

    public SortBy? By(string head) => head.Equals(Now?.Name, StringComparison.OrdinalIgnoreCase) ? Now : null;

    public RenderFragment Head(object receiver, string head, bool isWords, bool saysItIsOn, RenderFragment words) => builder =>
    {
        var on = By(head);
        var next = new SortBy(head, on == null ? !isWords : !on.Down);
        if (Href != null)
        {
            builder.OpenElement(0, "a");
            builder.AddAttribute(1, "class", "sort");
            builder.AddAttribute(2, "href", Href(next));
            builder.AddAttribute(3, "aria-current", saysItIsOn && on != null ? "true" : null);
        }
        else
        {
            builder.OpenElement(4, "button");
            builder.AddAttribute(5, "type", "button");
            builder.AddAttribute(6, "class", "sort");
            builder.AddAttribute(7, "aria-pressed", !saysItIsOn ? null : on == null ? "false" : "true");
            builder.AddAttribute(8, "onclick", EventCallback.Factory.Create<MouseEventArgs>(receiver, () => Pressed.InvokeAsync(next)));
        }

        builder.AddContent(9, words);
        builder.CloseElement();
    };
}
