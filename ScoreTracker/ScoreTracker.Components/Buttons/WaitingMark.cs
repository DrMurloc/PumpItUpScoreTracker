using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal static class WaitingMark
{
    public static readonly MarkupString OnAButton = Of("1.125rem");
    public static readonly MarkupString OnACard = Of("1.5rem");
    public static readonly MarkupString InAList = Of("1rem");
    public static readonly MarkupString InASwitch = Of(".6875rem");
    public static readonly MarkupString BesideAName = Of(".875rem");

    private static MarkupString Of(string size) =>
        new($"<span class=\"piu-pad\" style=\"--pad:{size}\" aria-hidden=\"true\"><i></i><i></i><i></i><i></i><i></i></span>");
}
