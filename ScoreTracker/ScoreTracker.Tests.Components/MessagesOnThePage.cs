using System.Text.Json;
using Bunit;

namespace ScoreTracker.Tests.Components;

internal sealed record MessageOnThePage(string Words, string? Tone, string? Label, int Act, string? Group, string[] Counts);

internal static class MessagesOnThePage
{
    private const string Shows = "PIU.toast";

    private static readonly JsonSerializerOptions AsTheBrowserGetsIt = new(JsonSerializerDefaults.Web);

    public static MessageOnThePage[] Messages(this BunitJSInterop browser) => browser.Invocations[Shows]
        .Select(shown => JsonSerializer.SerializeToElement(shown.Arguments[1], AsTheBrowserGetsIt).Deserialize<MessageOnThePage>(AsTheBrowserGetsIt)!).ToArray();

    public static Task PressInAMessage(this BunitJSInterop browser, IRenderedFragment page, string does, params int[] acts)
    {
        var given = browser.Invocations[Shows][0].Arguments[0]!;
        var presses = given.GetType().GetProperty("Value")!.GetValue(given)!;
        return page.InvokeAsync(() => presses.GetType().GetMethod(does)!.Invoke(presses, [acts]) as Task ?? Task.CompletedTask);
    }
}
