using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal static class WaitingMark
{
    public static readonly MarkupString OnAButton =
        new("<span class=\"piu-pad\" style=\"--pad:1.125rem\" aria-hidden=\"true\"><i></i><i></i><i></i><i></i><i></i></span>");
}
