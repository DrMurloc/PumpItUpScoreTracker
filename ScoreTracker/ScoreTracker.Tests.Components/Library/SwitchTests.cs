using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SwitchTests : ComponentTestBase
{
    public SwitchTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-016")]
    public async Task APressTurnsItAtOnceAndASaveThatFailsTurnsItBackAndSaysSo()
    {
        var answer = new TaskCompletionSource();
        var flip = RenderComponent<Glow>(p => p.Add(g => g.Answer, answer.Task));

        var pressed = flip.Find("input").ChangeAsync(new ChangeEventArgs { Value = true });
        flip.WaitForAssertion(() => Assert.Equal((true, "true"), (flip.Find("input").HasAttribute("data-on"), flip.Find("input").GetAttribute("aria-busy"))));
        Assert.Empty(flip.FindAll(".error"));

        answer.SetResult();
        await pressed;
        flip.WaitForAssertion(() => Assert.False(flip.Find("input").HasAttribute("data-on")));
        Assert.Equal("That didn’t save.", flip.Find($"#{flip.Find("input").GetAttribute("aria-describedby")}").TextContent);
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void WhereARowPrintsItsNameItIsStillReadAloud()
    {
        var alone = RenderComponent<Switch>(p => p.Add(s => s.Label, "My rivals"));
        var named = RenderComponent<Switch>(p => p.Add(s => s.Label, "My rivals").Add(s => s.HideLabel, true));

        Assert.Equal(("switch", "My rivals"), (alone.Find("input").GetAttribute("role"), alone.Find(".piu-check > .text").TextContent));
        Assert.Equal("My rivals", named.Find("input").GetAttribute("aria-label"));
        Assert.Empty(named.FindAll(".text"));
    }

    private sealed class Glow : ComponentBase
    {
        private bool _on;
        private bool _saving;
        private string? _error;

        [Parameter]
        public Task Answer { get; set; } = Task.CompletedTask;

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<Switch>(0);
            builder.AddComponentParameter(1, "Label", "Show difficulty glow");
            builder.AddComponentParameter(2, "Value", _on);
            builder.AddComponentParameter(3, "Busy", _saving);
            builder.AddComponentParameter(4, "Error", _error);
            builder.AddComponentParameter(5, "ValueChanged", EventCallback.Factory.Create<bool>(this, SaveAsync));
            builder.CloseComponent();
        }

        private async Task SaveAsync(bool on)
        {
            (_on, _saving) = (on, true);
            await Answer;
            (_on, _saving, _error) = (!on, false, "That didn’t save.");
        }
    }
}
