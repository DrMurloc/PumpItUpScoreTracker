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
        Label = L["Undo"], Does = nameof(Presses.PutBack), Act = Keep(new Act(words, SaysNothing(back), isBack))
    });

    [Says("For something people do several times in a row. `many` makes the words for a number, and one Undo runs every `back`.")]
    public void Undo(string words, Func<int, string> many, Func<Task> back, string? isBack = null)
    {
        Undo(new Act(words, SaysNothing(back), isBack, many(2)), many);
    }

    [Says("The same for `count` things done in one go, as in a pull over several switches: they’re counted one by one, and `back` puts them all back. What `back` answers is said then, or the usual words when it answers nothing. Call what you get to take the message away, when they were put back on the page.")]
    public Action Undo(string words, Func<int, string> many, int count, Func<Task<string?>> back)
    {
        var act = Undo(new Act(count > 1 ? many(count) : words, back, null, many(2), count), many);
        return () => _saying = TakeAwayAsync(act, _saying);
    }

    [Says("The same, with a link.")]
    public void Go(string words, string label, string href) => Show(new Message(words, IconName.Good, Tone.Good) { Label = label, Href = href });

    [Says("Something to know that’s neither done nor wrong. With `act`, a button of the page’s own: “Redo”. Call what you get to take the message away.")]
    public Action Tell(string words, string? label = null, Func<Task>? act = null)
    {
        var id = act == null ? 0 : Keep(new Act(words, SaysNothing(act)));
        Show(new Message(words, IconName.Info) { Label = label, Does = nameof(Presses.TryAgain), Act = id });
        return () => _saying = TakeAwayAsync(id, _saying);
    }

    [Says("Something went wrong. Stays until it’s closed. With `again`, a “Try again” button. When that fails too, the same message comes again.")]
    public void Fail(string words, Func<Task>? again = null) => Fail(words, again, []);

    public void Dispose()
    {
        _isGone = true;
        _presses?.Dispose();
    }

    private static Func<Task<string?>> SaysNothing(Func<Task> back) => async () =>
    {
        await back();
        return null;
    };

    private int Undo(Act act, Func<int, string> many)
    {
        var id = Keep(act);
        var counts = _acts.Where(each => each.Value.Group == act.Group).OrderByDescending(each => each.Key).Select(each => each.Value.Count).ToArray();
        Show(new Message(act.Words, IconName.Done)
        {
            Label = L["Undo"], Does = nameof(Presses.PutBack), Act = id, Group = act.Group,
            Counts = Enumerable.Range(2, counts.Length - 1).Select(last => many(counts.Take(last).Sum())).ToArray()
        });
        return id;
    }

    private void Fail(string words, Func<Task>? again, int[] answers) => Show(new Message(words, IconName.Wrong, Tone.Danger)
    {
        Lasts = 0, Label = again == null ? null : L["Try again"].Value, Does = nameof(Presses.TryAgain), Act = again == null ? 0 : Keep(new Act(words, SaysNothing(again))), Answers = answers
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
        var (stuck, said, count) = (new List<Act>(), new List<string>(), backs.Sum(back => back.Count));
        foreach (var back in backs)
        {
            var (works, says) = await RunAsync(back);
            if (!works) stuck.Add(back);
            else if (says != null) said.Add(says);
        }

        if (stuck.Count == 0)
            Show(new Message(said.Count > 0 ? string.Join(" ", said) : count > 1 ? L["All {0} are back", count] : backs[0].IsBack ?? L["Put back"], IconName.Good, Tone.Good) { Answers = answers });
        else
            Fail(stuck.Count == backs.Length ? L["Couldn’t put it back."] : L["Couldn’t undo: {0}", string.Join(" · ", stuck.Select(each => each.Words))], () => PutBackAsync([.. stuck], []), answers);
    }

    private async Task TryAgainAsync(int act)
    {
        if (Take(act) is { } again && !(await RunAsync(again)).Works) Fail(again.Words, again.Runs, [act]);
    }

    private async Task<(bool Works, string? Says)> RunAsync(Act act)
    {
        try
        {
            return (true, await act.Runs());
        }
        catch (Exception problem)
        {
            log.LogError(problem, "What a message’s button asked for failed");
            return (false, null);
        }
    }

    private async Task TakeAwayAsync(int act, Task before)
    {
        await before;
        if (_isGone || !_acts.ContainsKey(act)) return;
        try
        {
            await page.InvokeVoidAsync("PIU.untoast", act);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (Exception problem)
        {
            log.LogError(problem, "A message didn’t go away");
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

    private sealed record Act(string Words, Func<Task<string?>> Runs, string? IsBack = null, string? Group = null, int Count = 1);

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
