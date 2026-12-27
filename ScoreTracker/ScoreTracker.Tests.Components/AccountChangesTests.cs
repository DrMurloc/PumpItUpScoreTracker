using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.Account.Settings;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class AccountChangesTests : ComponentTestBase
{
    private static readonly TimeSpan AlmostEight = TimeSpan.FromSeconds(7.9);
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(.2);

    private readonly ClockInHand _clock = new();
    private readonly List<MixEnum?> _saves = new();
    private readonly AccountChanges _account;
    private Func<MixEnum?, Task> _whenSaving = _ => Task.CompletedTask;

    public AccountChangesTests()
    {
        var me = new User(Guid.NewGuid(), Name.From("NIGHTJAR"), true, null, new Uri("https://example.invalid/a.png"), null);
        _account = new AccountChanges(new AccountAnswers(me, MixEnum.Phoenix2), Services.GetRequiredService<IStringLocalizer<App>>(),
            Services.GetRequiredService<Toasts>(), NullLogger.Instance, _clock, act =>
            {
                act();
                return Task.CompletedTask;
            }, () => { });
    }

    private MixEnum? Shown => _account.Answers.PinnedColors;

    private Task Pick(MixEnum? mix) => _account.ChangeAsync(_account.Answers with { PinnedColors = mix }, async answers =>
    {
        await _whenSaving(answers.PinnedColors);
        _saves.Add(answers.PinnedColors);
    });

    private bool WasSaidToHaveFailed => JSInterop.Invocations.Any(call => call.Identifier == "PIU.toast" && $"{call.Arguments[1]}".Contains("didn’t work"));

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task AChangeIsSavedAtOnceAndSaysSoWithAnUndoForEightSeconds()
    {
        await Pick(MixEnum.XX);

        Assert.Equal(new MixEnum?[] { MixEnum.XX }, _saves);
        Assert.Equal(new WhatWasSaid("Account: Saved", true), _account.Said);
        _clock.Turn(AlmostEight);
        Assert.NotNull(_account.Said);
        _clock.Turn(AMoment);
        Assert.Null(_account.Said);
        Assert.Equal(MixEnum.XX, Shown);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task AfterTwoQuickChangesUndoSavesWhatWasThereBeforeTheFirst()
    {
        await Pick(MixEnum.XX);
        _clock.Turn(AlmostEight);
        await Pick(MixEnum.Rise);
        _clock.Turn(AlmostEight);

        await _account.UndoAsync();

        Assert.Equal(new MixEnum?[] { MixEnum.XX, MixEnum.Rise, null }, _saves);
        Assert.Null(Shown);
        Assert.Equal(new WhatWasSaid("Put back"), _account.Said);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task AChangeAfterTheEightSecondsStartsAnew()
    {
        await Pick(MixEnum.XX);
        _clock.Turn(AlmostEight + AMoment);
        await Pick(MixEnum.Rise);

        await _account.UndoAsync();

        Assert.Equal(MixEnum.XX, Shown);
        Assert.Equal(MixEnum.XX, _saves[^1]);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task TheUndoStaysWhileItHasTheFocus()
    {
        await Pick(MixEnum.XX);
        _account.Hold(true);
        _clock.Turn(TimeSpan.FromMinutes(1));
        Assert.True(_account.Said?.CanUndo);

        _account.Hold(false);

        Assert.Null(_account.Said);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task ChangesAreSavedInTheOrderTheyWereMadeAndShownBeforeTheyAreSaved()
    {
        var first = new TaskCompletionSource();
        _whenSaving = mix => mix == MixEnum.XX ? first.Task : Task.CompletedTask;

        var one = Pick(MixEnum.XX);
        var two = Pick(MixEnum.Rise);
        Assert.Empty(_saves);
        Assert.Null(_account.Said);
        Assert.Equal(MixEnum.Rise, Shown);

        first.SetResult();
        await Task.WhenAll(one, two);

        Assert.Equal(new MixEnum?[] { MixEnum.XX, MixEnum.Rise }, _saves);
        Assert.Equal(MixEnum.Rise, Shown);
        await _account.UndoAsync();
        Assert.Null(Shown);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task AChangeThatWasNotSavedIsSaidAndTheSettingShowsWhatIs()
    {
        await Pick(MixEnum.XX);
        _whenSaving = _ => throw new InvalidOperationException("the database is away");

        await Pick(MixEnum.Rise);

        Assert.True(WasSaidToHaveFailed);
        Assert.Equal(MixEnum.XX, Shown);
        _whenSaving = _ => Task.CompletedTask;
        await _account.UndoAsync();
        Assert.Null(Shown);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task AFirstChangeThatWasNotSavedLeavesNothingToUndo()
    {
        _whenSaving = _ => throw new InvalidOperationException("the database is away");

        await Pick(MixEnum.Rise);

        Assert.Null(_account.Said);
        Assert.Null(Shown);
        _whenSaving = _ => Task.CompletedTask;
        await Pick(MixEnum.XX);
        await _account.UndoAsync();
        Assert.Null(Shown);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task AChangeSavedAfterItsSettingWasLeftSaysNothingInTheNextOne()
    {
        var slow = new TaskCompletionSource();
        _whenSaving = _ => slow.Task;
        var change = Pick(MixEnum.XX);

        _account.Leave();
        slow.SetResult();
        await change;

        Assert.Null(_account.Said);
        Assert.Equal(MixEnum.XX, Shown);
        Assert.Equal(new MixEnum?[] { MixEnum.XX }, _saves);
    }

    [Fact]
    public async Task WhatIsLearnedInBetweenEndsTheUndo()
    {
        await Pick(MixEnum.XX);

        _account.Learn(_account.Answers with { Token = Guid.NewGuid() });
        await _account.UndoAsync();

        Assert.Equal(MixEnum.XX, Shown);
        Assert.NotNull(_account.Answers.Token);
    }
}
