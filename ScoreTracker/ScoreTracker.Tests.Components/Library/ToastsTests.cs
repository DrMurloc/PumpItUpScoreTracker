using System.Text.Json;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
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

    private Said[] Shown => JSInterop.Invocations[Shows].Select(shown => JsonSerializer.SerializeToElement(shown.Arguments[1], AsTheBrowserGetsIt).Deserialize<Said>(AsTheBrowserGetsIt)!).ToArray();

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
    public async Task WhatWentWrongCanBeTriedAgain()
    {
        var tries = 0;
        Toasts.Fail("Couldn’t save the draw.", () => Task.FromResult(tries++));

        await PressAsync("TryAgain", Shown[0].Act);

        Assert.Equal(("Try again", 1), (Shown[0].Label, tries));
    }

    private Task PressAsync(string does, params int[] acts)
    {
        var given = JSInterop.Invocations[Shows][0].Arguments[0]!;
        var presses = given.GetType().GetProperty("Value")!.GetValue(given)!;
        return presses.GetType().GetMethod(does)!.Invoke(presses, [acts]) as Task ?? Task.CompletedTask;
    }

    private sealed record Said(string Words, string? Tone, int Lasts, string? Label, string? Href, int Act, string? Group, string[] Counts, string Dismiss);
}
