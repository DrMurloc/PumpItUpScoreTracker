using System.Text.Json;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ToastsTests : ComponentTestBase
{
    private const string Shows = "PIU.toast";

    private static readonly JsonSerializerOptions AsTheBrowserGetsIt = new(JsonSerializerDefaults.Web);

    public ToastsTests()
    {
        JSInterop.SetupVoid(Shows, _ => true).SetVoidResult();
    }

    private Toasts Toasts => Services.GetRequiredService<Toasts>();

    private Said[] Shown => JSInterop.Invocations[Shows].Select(shown => SaidIn(shown.Arguments[1])).ToArray();

    [Fact]
    [Trait("Verifies", "LIB-011")]
    public void WhatHappenedIsSaidForEightSecondsAndAFailureStays()
    {
        Toasts.Say("The draw is on Discord");
        Toasts.Go("Import finished. 14 new scores.", "See them", "/Player/7/Sessions");
        Toasts.Fail("Couldn’t save the draw.");

        Assert.Equal([("The draw is on Discord", "ok", 8000), ("Import finished. 14 new scores.", "ok", 8000), ("Couldn’t save the draw.", "danger", 0)], Shown.Select(said => (said.Words, said.Tone, said.Lasts)));
        Assert.Equal([(null, null), ("See them", "/Player/7/Sessions"), (null, null)], Shown.Select(said => (said.Label, said.Href)));
        Assert.All(Shown, said => Assert.Equal("Dismiss", said.Dismiss));
    }

    [Theory]
    [InlineData("TWISTR is your rival again", "TWISTR is your rival again")]
    [InlineData(null, "Put back")]
    [Trait("Verifies", "LIB-011")]
    public async Task UndoRunsWhatPutsItBackAndThenSaysWhatIsBack(string? isBack, string says)
    {
        var back = 0;
        Toasts.Undo("Removed TWISTR from your rivals", () => Task.FromResult(back++), isBack);
        Assert.Equal(("Undo", 0), (Shown[0].Label, back));

        await PressAsync("PutBack", Shown[0].Act);

        Assert.Equal((1, says, "ok", 8000), (back, Shown[1].Words, Shown[1].Tone, Shown[1].Lasts));
        await PressAsync("PutBack", Shown[0].Act);
        Assert.Equal((1, 2), (back, Shown.Length));
    }

    [Fact]
    [Trait("Verifies", "LIB-011")]
    public async Task ThreeRivalsQuicklyAreCountedAndOneUndoPutsAllThreeBackTheLastFirst()
    {
        var back = new List<string>();
        foreach (var rival in new[] { "TWISTR", "BRACKETS", "Rocío" })
            Toasts.Undo($"Removed {rival} from your rivals", count => $"Removed {count} rivals", () =>
            {
                back.Add(rival);
                return Task.CompletedTask;
            });

        Assert.Single(Shown.Select(said => said.Group).Distinct());
        Assert.Equal(["", "Removed 2 rivals", "Removed 2 rivals, Removed 3 rivals"], Shown.Select(said => string.Join(", ", said.Counts)));
        await PressAsync("PutBack", Shown.Select(said => said.Act).ToArray());

        Assert.Equal(["Rocío", "BRACKETS", "TWISTR"], back);
        Assert.Equal("All 3 are back", Shown[^1].Words);
    }

    [Fact]
    [Trait("Verifies", "LIB-011")]
    public async Task ThreeInOneGoCountAsThreeAndSoDoTheyWithWhatComesAfterThem()
    {
        var back = new List<string>();
        PullOver("one", "two", "three");
        PullOver("four");
        PullOver("five", "six");

        Assert.Equal(["Switched off 3", "Switched off four", "Switched off 2"], Shown.Select(said => said.Words));
        Assert.Equal(["", "Switched off 4", "Switched off 3, Switched off 6"], Shown.Select(said => string.Join(", ", said.Counts)));
        await PressAsync("PutBack", Shown.Select(said => said.Act).ToArray());

        Assert.Equal(["five", "six", "four", "one", "two", "three"], back);
        Assert.Equal("All 6 are back", Shown[^1].Words);
        return;

        void PullOver(params string[] names) => Toasts.Undo($"Switched off {names[0]}", count => $"Switched off {count}", names.Length, () =>
        {
            back.AddRange(names);
            return Task.FromResult<string?>(null);
        });
    }

    [Fact]
    [Trait("Verifies", "LIB-011")]
    public async Task WhatUndoAnswersIsSaidInPlaceOfTheUsualWords()
    {
        Toasts.Undo("Switched off one", count => $"Switched off {count}", 1, () => Task.FromResult<string?>("One waits for its switch."));

        await PressAsync("PutBack", Shown[0].Act);

        Assert.Equal(("One waits for its switch.", "ok"), (Shown[1].Words, Shown[1].Tone));
    }

    [Fact]
    [Trait("Verifies", "LIB-011")]
    public async Task AMessageIsTakenAwayWhenThePageItselfPutItBackAndOnlyWhileItStands()
    {
        const string goes = "PIU.untoast";
        JSInterop.SetupVoid(goes, _ => true).SetVoidResult();
        var takeAway = Toasts.Undo("Switched off one", count => $"Switched off {count}", 1, () => Task.FromResult<string?>(null));

        takeAway();
        Assert.Equal([Shown[0].Act], JSInterop.Invocations[goes].Select(call => (int)call.Arguments[0]!));
        await PressAsync("Forget", Shown[0].Act);
        takeAway();

        Assert.Single(JSInterop.Invocations[goes]);
    }

    [Fact]
    [Trait("Verifies", "LIB-011")]
    public async Task WhatIsNeitherDoneNorWrongIsToldAndCanHaveAButtonOfThePages()
    {
        const string goes = "PIU.untoast";
        JSInterop.SetupVoid(goes, _ => true).SetVoidResult();
        var again = 0;
        var takeAway = Toasts.Tell("Undone", "Redo", () => Task.FromResult(again++));
        Toasts.Tell("No other chart fits here.");
        Assert.Equal([("Undone", "Redo", 8000), ("No other chart fits here.", null, 8000)], Shown.Select(said => (said.Words, said.Label, said.Lasts)));
        Assert.DoesNotContain(Shown, said => said.Tone is "ok" or "danger");

        takeAway();
        Assert.Equal([Shown[0].Act], JSInterop.Invocations[goes].Select(call => (int)call.Arguments[0]!));
        await PressAsync("TryAgain", Shown[0].Act);
        Assert.Equal((1, 2), (again, Shown.Length));
    }

    [Fact]
    [Trait("Verifies", "LIB-011")]
    public async Task OneWhoseMessageHasGoneIsNotCountedWithTheNext()
    {
        var back = 0;
        Remove();
        Remove();
        await PressAsync("Forget", Shown[0].Act, Shown[1].Act);
        Remove();

        Assert.Empty(Shown[2].Counts);
        await PressAsync("PutBack", Shown[0].Act);
        Assert.Equal(0, back);
        return;

        void Remove() => Toasts.Undo("Deleted a set", count => $"Deleted {count} sets", () => Task.FromResult(back++));
    }

    [Fact]
    [Trait("Verifies", "LIB-011")]
    public async Task WhatCantBePutBackSaysSoAndThatStays()
    {
        Toasts.Undo("Deleted Doubles warm-up", () => throw new TimeoutException());

        await PressAsync("PutBack", Shown[0].Act);

        Assert.Equal(("Couldn’t put it back.", "danger", 0), (Shown[1].Words, Shown[1].Tone, Shown[1].Lasts));
    }

    [Fact]
    [Trait("Verifies", "LIB-011")]
    public async Task WhenOneOfThreeCantBePutBackTheOthersAreAndItIsNamedAndCanBeTriedAgain()
    {
        var back = new List<string>();
        var isStuck = true;
        foreach (var rival in new[] { "TWISTR", "BRACKETS", "Rocío" })
            Toasts.Undo($"Removed {rival} from your rivals", count => $"Removed {count} rivals", () =>
            {
                if (rival == "BRACKETS" && isStuck) throw new TimeoutException();
                back.Add(rival);
                return Task.CompletedTask;
            }, $"{rival} is your rival again");
        var acts = Shown.Select(said => said.Act).ToArray();

        await PressAsync("PutBack", acts);
        Assert.Equal(["Rocío", "TWISTR"], back);
        Assert.Equal(("Couldn’t undo: Removed BRACKETS from your rivals", "danger", "Try again"), (Shown[^1].Words, Shown[^1].Tone, Shown[^1].Label));
        Assert.Equal(acts, Shown[^1].Answers);

        isStuck = false;
        await PressAsync("TryAgain", Shown[^1].Act);
        Assert.Equal(["Rocío", "TWISTR", "BRACKETS"], back);
        Assert.Equal("BRACKETS is your rival again", Shown[^1].Words);
    }

    [Fact]
    [Trait("Verifies", "LIB-011")]
    public async Task WhatWentWrongCanBeTriedAgainAndSaysSoWhenItGoesWrongAgain()
    {
        var (tries, log) = (0, new Mock<ILogger<Toasts>>());
        Services.AddSingleton(log.Object);
        Toasts.Fail("Couldn’t save the draw.", () => ++tries < 3 ? throw new TimeoutException() : Task.CompletedTask);

        await PressAsync("TryAgain", Shown[0].Act);
        await PressAsync("TryAgain", Shown[1].Act);
        Assert.Equal([("Couldn’t save the draw.", "Try again", 0), ("Couldn’t save the draw.", "Try again", 0), ("Couldn’t save the draw.", "Try again", 0)], Shown.Select(said => (said.Words, said.Label, said.Lasts)));
        Assert.Equal([Shown[0].Act], Shown[1].Answers);
        log.Verify(each => each.Log(LogLevel.Error, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<TimeoutException>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Exactly(2));

        await PressAsync("TryAgain", Shown[2].Act);
        Assert.Equal((3, 3), (tries, Shown.Length));
    }

    [Fact]
    [Trait("Verifies", "LIB-014")]
    public async Task AMessageIsSentAgainUnderItsOwnNumberUntilAnyOfThemIsAnsweredAndTheNextOneWaitsForThat()
    {
        var (page, answer) = (new Mock<IJSRuntime>(), new TaskCompletionSource<IJSVoidResult>());
        var (again, next) = (new TaskCompletionSource(), new TaskCompletionSource());
        page.SetupSequence(each => each.InvokeAsync<IJSVoidResult>(Shows, It.IsAny<object?[]>()))
            .Returns(new ValueTask<IJSVoidResult>(answer.Task))
            .Returns(() =>
            {
                again.SetResult();
                return new ValueTask<IJSVoidResult>(new TaskCompletionSource<IJSVoidResult>().Task);
            })
            .Returns(() =>
            {
                next.SetResult();
                return ValueTask.FromResult<IJSVoidResult>(null!);
            });
        var toasts = OnA(page.Object);

        toasts.Say("Import finished.");
        toasts.Say("The draw is on Discord");
        await again.Task;
        answer.SetResult(null!);
        await next.Task;

        var sent = page.Invocations.Select(each => SaidIn(((object?[])each.Arguments[1])[1])).ToArray();
        Assert.Equal(["Import finished.", "Import finished.", "The draw is on Discord"], sent.Select(said => said.Words));
        Assert.Equal([2, 1], sent.GroupBy(said => said.Id).Select(same => same.Count()));
    }

    [Fact]
    [Trait("Verifies", "LIB-014")]
    public void OnceThePageHasGoneNothingIsSentToItAnyMore()
    {
        var answer = new TaskCompletionSource<IJSVoidResult>();
        var page = new Mock<IJSRuntime>();
        page.Setup(each => each.InvokeAsync<IJSVoidResult>(Shows, It.IsAny<object?[]>())).Returns(new ValueTask<IJSVoidResult>(answer.Task));
        var toasts = OnA(page.Object);
        toasts.Say("Import finished.");
        toasts.Say("The draw is on Discord");

        toasts.Dispose();
        answer.SetResult(null!);

        Assert.Single(page.Invocations);
    }

    private Toasts OnA(IJSRuntime page) => new(page, Services.GetRequiredService<IStringLocalizer>(), Services.GetRequiredService<ILogger<Toasts>>());

    private Task PressAsync(string does, params int[] acts)
    {
        var given = JSInterop.Invocations[Shows][0].Arguments[0]!;
        var presses = given.GetType().GetProperty("Value")!.GetValue(given)!;
        return presses.GetType().GetMethod(does)!.Invoke(presses, [acts]) as Task ?? Task.CompletedTask;
    }

    private static Said SaidIn(object? message) => JsonSerializer.SerializeToElement(message, AsTheBrowserGetsIt).Deserialize<Said>(AsTheBrowserGetsIt)!;

    private sealed record Said(Guid Id, string Words, string? Tone, int Lasts, string? Label, string? Href, int Act, string? Group, string[] Counts, int[] Answers, string Dismiss);
}
