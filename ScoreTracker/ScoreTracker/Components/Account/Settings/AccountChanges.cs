using Microsoft.Extensions.Localization;
using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.Account.Settings;

public sealed record WhatWasSaid(string Words, bool CanUndo = false);

public sealed class AccountChanges(
    AccountAnswers answers,
    IStringLocalizer<App> l,
    Toasts toasts,
    ILogger log,
    TimeProvider clock,
    Func<Action, Task> onThePage,
    Action redraw) : IDisposable
{
    private static readonly TimeSpan Stands = TimeSpan.FromSeconds(8);

    private AccountAnswers _saved = answers;
    private AccountAnswers? _before;
    private Func<AccountAnswers, Task<AccountAnswers>>? _save;
    private Task _saving = Task.CompletedTask;
    private int _asked;
    private int _setting;
    private ITimer? _timer;
    private bool _isHeld;
    private bool _isOver;

    public AccountAnswers Answers { get; private set; } = answers;

    public AccountAnswers Saved => _saved;

    public WhatWasSaid? Said { get; private set; }

    public Task EverySaveAsync() => _saving;

    public Task ChangeAsync(AccountAnswers to, Func<AccountAnswers, Task> save) => ChangeAsync(to, async answers =>
    {
        await save(answers);
        return answers;
    });

    public async Task ChangeAsync(AccountAnswers to, Func<AccountAnswers, Task<AccountAnswers>> save)
    {
        var (setting, before) = (_setting, _before ??= Answers);
        if (!await IsSavedAsync(to, save) || setting != _setting) return;
        (_before, _save) = (_before ?? before, save);
        Say(new WhatWasSaid(l["Account: Saved"], true));
    }

    public async Task UndoAsync()
    {
        if (Said is not { CanUndo: true } || _before is not { } before || _save is not { } save) return;
        var setting = _setting;
        if (!await IsSavedAsync(before, save) || setting != _setting) return;
        Settle();
        Say(l["Put back"]);
    }

    public async Task<bool> SaveWithoutUndoAsync(AccountAnswers to, Func<AccountAnswers, Task<AccountAnswers>> save, string? said = null)
    {
        Settle();
        var setting = _setting;
        var isSaved = await IsSavedAsync(to, save);
        if (isSaved && said != null && setting == _setting) Say(said);
        return isSaved;
    }

    public void Leave()
    {
        _setting++;
        Settle();
    }

    public void Learn(AccountAnswers now)
    {
        Leave();
        Answers = _saved = now;
        redraw();
    }

    public void Say(string words) => Say(new WhatWasSaid(words));

    public void Hold(bool isHeld)
    {
        _isHeld = isHeld;
        if (_isOver && !isHeld) Settle();
    }

    private void Settle()
    {
        _timer?.Dispose();
        (_timer, Said, _before, _save, _isHeld, _isOver) = (null, null, null, null, false, false);
        redraw();
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }

    private void Say(WhatWasSaid words)
    {
        _timer?.Dispose();
        (Said, _isOver) = (words, false);
        ITimer? own = null;
        own = _timer = clock.CreateTimer(_ => onThePage(() =>
        {
            if (own != _timer) return;
            _isOver = true;
            if (!_isHeld) Settle();
        }), null, Stands, Timeout.InfiniteTimeSpan);
        redraw();
    }

    private async Task<bool> IsSavedAsync(AccountAnswers to, Func<AccountAnswers, Task<AccountAnswers>> save)
    {
        var (mine, before, done) = (++_asked, _saving, new TaskCompletionSource());
        _saving = done.Task;
        Answers = to;
        redraw();
        await before;
        try
        {
            _saved = await save(to);
            return true;
        }
        catch (Exception problem)
        {
            log.LogError(problem, "A change on the Account page was not saved");
            toasts.Fail(l["Account: That didn’t work."]);
            if (Said is not { CanUndo: true }) _before = null;
            return false;
        }
        finally
        {
            if (mine == _asked) Answers = _saved;
            redraw();
            done.SetResult();
        }
    }
}
