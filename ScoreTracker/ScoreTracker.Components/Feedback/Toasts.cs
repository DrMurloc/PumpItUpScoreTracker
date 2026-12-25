using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace ScoreTracker.Components;

[Says("A service, not a tag: `@inject Toasts Toasts`. It draws in the bottom left corner, on a phone above the Dock, and inside a dialog when one is open. Three at most.")]
[AnswersKey("Tab", "Reaches the message right after the thing you pressed. While the focus is in it, it stays.")]
[AnswersKey("Esc", "Closes the newest one, when the focus is in it.")]
public sealed class Toasts(IJSRuntime page, IStringLocalizer L, ILogger<Toasts> log) : IDisposable
{
    private const int Stands = 8_000;

    private readonly Dictionary<int, Act> _acts = [];
    private DotNetObjectReference<Presses>? _presses;
    private int _last;

    [Says("Something happened. Eight seconds.")]
    public void Say(string words) => Show(new Message(words, IconName.Good, Tone.Good));

    [Says("The same, with Undo. `back` is what Undo runs. The button works while it runs, and then the message says what is back, in the words of `isBack` when you give them. Without a connection the clock waits.")]
    public void Undo(string words, Func<Task> back, string? isBack = null) => Show(new Message(words, IconName.Done)
    {
        Label = L["Undo"], Does = nameof(Presses.PutBack), Act = Keep(new Act(back, isBack))
    });

    [Says("For something people do several times in a row. `many` makes the words for a number, and one Undo runs every `back`.")]
    public void Undo(string words, Func<int, string> many, Func<Task> back, string? isBack = null)
    {
        var group = many(2);
        var act = Keep(new Act(back, isBack, group));
        Show(new Message(words, IconName.Done)
        {
            Label = L["Undo"], Does = nameof(Presses.PutBack), Act = act, Group = group,
            Counts = Enumerable.Range(2, _acts.Values.Count(each => each.Group == group) - 1).Select(many).ToArray()
        });
    }

    [Says("The same, with a link.")]
    public void Go(string words, string label, string href) => Show(new Message(words, IconName.Good, Tone.Good) { Label = label, Href = href });

    [Says("Something went wrong. Stays until it’s closed. With `again`, a “Try again” button.")]
    public void Fail(string words, Func<Task>? again = null) => Show(new Message(words, IconName.Wrong, Tone.Danger)
    {
        Lasts = 0, Label = again == null ? null : L["Try again"].Value, Does = nameof(Presses.TryAgain), Act = again == null ? 0 : Keep(new Act(again))
    });

    public void Dispose() => _presses?.Dispose();

    private int Keep(Act act)
    {
        _acts[++_last] = act;
        return _last;
    }

    private async Task PutBackAsync(int[] acts)
    {
        var backs = acts.Reverse().Select(Take).OfType<Act>().ToArray();
        if (backs.Length == 0) return;
        try
        {
            foreach (var back in backs) await back.Runs();
        }
        catch (Exception problem)
        {
            log.LogError(problem, "What Undo asked for failed");
            Fail(L["Couldn’t put it back."]);
            return;
        }

        Show(new Message(backs.Length > 1 ? L["All {0} are back", backs.Length] : backs[0].IsBack ?? L["Put back"], IconName.Good, Tone.Good));
    }

    private Act? Take(int act) => _acts.Remove(act, out var taken) ? taken : null;

    private void Show(Message message) => _ = ShowAsync(message);

    private async Task ShowAsync(Message message)
    {
        try
        {
            _presses ??= DotNetObjectReference.Create(new Presses(this));
            await page.InvokeVoidAsync("PIU.toast", _presses, message with { Dismiss = L["Dismiss"], Close = IconArt.Draw(IconName.Close).Value });
        }
        catch (Exception gone) when (gone is JSDisconnectedException or TaskCanceledException)
        {
        }
        catch (Exception problem)
        {
            log.LogError(problem, "A message didn’t show");
        }
    }

    private sealed record Act(Func<Task> Runs, string? IsBack = null, string? Group = null);

    private sealed record Message(string Words, string Picture, string? Tone)
    {
        public Message(string words, IconName picture, Tone tone = default) : this(words, IconArt.Draw(picture).Value, tone.Sign())
        {
        }

        public int Lasts { get; init; } = Stands;

        public string? Label { get; init; }

        public string? Does { get; init; }

        public string? Href { get; init; }

        public int Act { get; init; }

        public string? Group { get; init; }

        public string[] Counts { get; init; } = [];

        public string Dismiss { get; init; } = "";

        public string Close { get; init; } = "";
    }

    private sealed class Presses(Toasts toasts)
    {
        [JSInvokable]
        public Task PutBack(int[] acts) => toasts.PutBackAsync(acts);

        [JSInvokable]
        public Task TryAgain(int[] acts) => toasts.Take(acts[0])?.Runs() ?? Task.CompletedTask;

        [JSInvokable]
        public void Forget(int[] acts) => Array.ForEach(acts, act => toasts.Take(act));
    }
}
