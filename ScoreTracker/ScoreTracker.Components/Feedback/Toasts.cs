using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace ScoreTracker.Components;

[Says("A service, not a tag: `@inject Toasts Toasts`. It draws in the bottom left corner, on a phone above the Dock, and inside a dialog when one is open. Three at most.")]
[AnswersKey("Tab", "Reaches the message right after the thing you pressed, or after the next row when that has gone. While the focus is in it, it stays.")]
[AnswersKey("Esc", "Closes the newest one, when the focus is in it.")]
public sealed class Toasts(IJSRuntime page, IStringLocalizer L, ILogger<Toasts> log) : IDisposable
{
    private const int Stands = 8_000;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(3);

    private readonly Dictionary<int, Act> _acts = [];
    private DotNetObjectReference<Presses>? _presses;
    private Task _saying = Task.CompletedTask;
    private int _last;
    private bool _isGone;

    [Says("Something happened. Eight seconds.")]
    public void Say(string words) => Show(new Message(words, IconName.Good, Tone.Good));

    [Says("The same, with Undo. `back` is what Undo runs. The button works while it runs, and then the message says what is back, in the words of `isBack` when you give them. When it throws, the message says so, with “Try again”. Without a connection the clock waits.")]
    public void Undo(string words, Func<Task> back, string? isBack = null) => Show(new Message(words, IconName.Done)
    {
        Label = L["Undo"], Does = nameof(Presses.PutBack), Act = Keep(new Act(words, back, isBack))
    });

    [Says("For something people do several times in a row. `many` makes the words for a number, and one Undo runs every `back`.")]
    public void Undo(string words, Func<int, string> many, Func<Task> back, string? isBack = null)
    {
        var group = many(2);
        var act = Keep(new Act(words, back, isBack, group));
        Show(new Message(words, IconName.Done)
        {
            Label = L["Undo"], Does = nameof(Presses.PutBack), Act = act, Group = group,
            Counts = Enumerable.Range(2, _acts.Values.Count(each => each.Group == group) - 1).Select(many).ToArray()
        });
    }

    [Says("The same, with a link.")]
    public void Go(string words, string label, string href) => Show(new Message(words, IconName.Good, Tone.Good) { Label = label, Href = href });

    [Says("Something went wrong. Stays until it’s closed. With `again`, a “Try again” button. When that fails too, the same message comes again.")]
    public void Fail(string words, Func<Task>? again = null) => Fail(words, again, []);

    public void Dispose()
    {
        _isGone = true;
        _presses?.Dispose();
    }

    private void Fail(string words, Func<Task>? again, int[] answers) => Show(new Message(words, IconName.Wrong, Tone.Danger)
    {
        Lasts = 0, Label = again == null ? null : L["Try again"].Value, Does = nameof(Presses.TryAgain), Act = again == null ? 0 : Keep(new Act(words, again)), Answers = answers
    });

    private int Keep(Act act)
    {
        _acts[++_last] = act;
        return _last;
    }

    private Task PutBackAsync(int[] acts) => PutBackAsync(acts.Reverse().Select(Take).OfType<Act>().ToArray(), acts);

    private async Task PutBackAsync(Act[] backs, int[] answers)
    {
        if (backs.Length == 0) return;
        var stuck = new List<Act>();
        foreach (var back in backs)
            if (!await WorksAsync(back)) stuck.Add(back);
        if (stuck.Count == 0)
            Show(new Message(backs.Length > 1 ? L["All {0} are back", backs.Length] : backs[0].IsBack ?? L["Put back"], IconName.Good, Tone.Good) { Answers = answers });
        else
            Fail(stuck.Count == backs.Length ? L["Couldn’t put it back."] : L["Couldn’t undo: {0}", string.Join(" · ", stuck.Select(each => each.Words))], () => PutBackAsync([.. stuck], []), answers);
    }

    private async Task TryAgainAsync(int act)
    {
        if (Take(act) is { } again && !await WorksAsync(again)) Fail(again.Words, again.Runs, [act]);
    }

    private async Task<bool> WorksAsync(Act act)
    {
        try
        {
            await act.Runs();
            return true;
        }
        catch (Exception problem)
        {
            log.LogError(problem, "What a message’s button asked for failed");
            return false;
        }
    }

    private Act? Take(int act) => _acts.Remove(act, out var taken) ? taken : null;

    private void Show(Message message) => _saying = ShowAsync(message with { Id = Guid.NewGuid(), Dismiss = L["Library: Dismiss"], Close = IconArt.Draw(IconName.Close).Value }, _saying);

    private async Task ShowAsync(Message message, Task before)
    {
        await before;
        _presses ??= DotNetObjectReference.Create(new Presses(this));
        var calls = new List<Task>();
        try
        {
            while (!_isGone)
            {
                calls.Add(page.InvokeVoidAsync("PIU.toast", _presses, message).AsTask());
                await Task.WhenAny([.. calls, Task.Delay(Patience)]);
                calls.RemoveAll(call => call.IsCanceled);
                if (calls.Find(call => call.IsCompleted) is not { } answer) continue;
                await answer;
                return;
            }
        }
        catch (JSDisconnectedException)
        {
        }
        catch (Exception problem)
        {
            log.LogError(problem, "A message didn’t show");
        }
    }

    private sealed record Act(string Words, Func<Task> Runs, string? IsBack = null, string? Group = null);

    private sealed record Message(string Words, string Picture, string? Tone)
    {
        public Message(string words, IconName picture, Tone tone = default) : this(words, IconArt.Draw(picture).Value, tone.Sign())
        {
        }

        public Guid Id { get; init; }

        public int Lasts { get; init; } = Stands;

        public string? Label { get; init; }

        public string? Does { get; init; }

        public string? Href { get; init; }

        public int Act { get; init; }

        public string? Group { get; init; }

        public string[] Counts { get; init; } = [];

        public int[] Answers { get; init; } = [];

        public string Dismiss { get; init; } = "";

        public string Close { get; init; } = "";
    }

    private sealed class Presses(Toasts toasts)
    {
        [JSInvokable]
        public Task PutBack(int[] acts) => toasts.PutBackAsync(acts);

        [JSInvokable]
        public void TryAgain(int[] acts) => _ = toasts.TryAgainAsync(acts[0]);

        [JSInvokable]
        public void Forget(int[] acts) => Array.ForEach(acts, act => toasts.Take(act));
    }
}
