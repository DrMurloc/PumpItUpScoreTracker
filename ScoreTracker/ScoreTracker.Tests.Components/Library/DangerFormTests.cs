using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class DangerFormTests : ComponentTestBase
{
    private int _deleted;
    private Func<Task> _delete = () => Task.CompletedTask;

    public DangerFormTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-022")]
    public async Task WithNothingPickedItSaysSoAndNothingCanBeSent()
    {
        var form = Draw(_ => { });

        Assert.Equal(("Nothing yet", "Select what to delete", "true"), (form.Find(".goes .nil").TextContent, Go(form).TextContent, Go(form).GetAttribute("aria-disabled")));
        Assert.True(Agree(form).HasAttribute("disabled"));
        Assert.Empty(form.FindAll(".stays"));
        await Go(form).ClickAsync(new());
        Assert.Equal(0, _deleted);
    }

    [Fact]
    [Trait("Verifies", "LIB-022")]
    public async Task ItSaysWhatGoesAndWhatStaysAndTakesATickBeforeItCanBeSent()
    {
        var form = Draw(p => p.Add(f => f.Loses, ["1,204 Phoenix 2 scores", "388 XX scores"]).Add(f => f.Keeps, ["718 Phoenix scores"]));
        Assert.Equal(["1,204 Phoenix 2 scores", "388 XX scores"], form.FindAll(".goes li").Select(line => line.TextContent));
        Assert.Equal(["718 Phoenix scores"], form.FindAll(".stays li").Select(line => line.TextContent));
        await Go(form).ClickAsync(new());
        Assert.Equal(0, _deleted);

        await TickAsync(form);
        Assert.Equal(("Delete 1,592 scores", null), (Go(form).TextContent, Go(form).GetAttribute("aria-disabled")));
        await Go(form).ClickAsync(new());

        Assert.Equal(1, _deleted);
        Assert.Equal("true", Go(form).GetAttribute("aria-disabled"));
        await Go(form).ClickAsync(new());
        Assert.Equal(1, _deleted);
    }

    [Theory]
    [Trait("Verifies", "LIB-022")]
    [InlineData("onchange")]
    [InlineData("onclick")]
    public async Task PickingSomethingElseTakesTheTickBackBeforeThePageHasCountedAgain(string by)
    {
        var form = Draw(p => p.Add(f => f.Loses, ["388 XX scores"]).AddChildContent<Checkbox>(q => q.Add(c => c.Label, "Phoenix")));
        await TickAsync(form);
        Assert.Null(Go(form).GetAttribute("aria-disabled"));

        await form.Find(".what").TriggerEventAsync(by, by == "onclick" ? new MouseEventArgs() : new ChangeEventArgs { Value = true });

        Assert.Equal("true", Go(form).GetAttribute("aria-disabled"));
        await Go(form).ClickAsync(new());
        Assert.Equal(0, _deleted);
    }

    [Theory]
    [Trait("Verifies", "LIB-022")]
    [InlineData(new[] { "402 XX scores" }, "Delete 1,592 scores")]
    [InlineData(new[] { "388 XX scores", "718 Phoenix scores" }, "Delete 1,592 scores")]
    [InlineData(new[] { "388 XX scores" }, "Delete 1,592 scores and play history")]
    public async Task WhenWhatGoesHasChangedTheTickIsGoneToo(string[] loses, string yes)
    {
        var form = Draw(p => p.Add(f => f.Loses, ["388 XX scores"]));
        await TickAsync(form);

        form.SetParametersAndRender(p => p.Add(f => f.Loses, ["388 XX scores"]).Add(f => f.Yes, "Delete 1,592 scores"));
        Assert.Null(Go(form).GetAttribute("aria-disabled"));
        form.SetParametersAndRender(p => p.Add(f => f.Loses, loses).Add(f => f.Yes, yes));

        Assert.Equal("true", Go(form).GetAttribute("aria-disabled"));
        await Go(form).ClickAsync(new());
        Assert.Equal(0, _deleted);
    }

    [Theory]
    [Trait("Verifies", "LIB-022")]
    [InlineData("NIGHTJAR", true)]
    [InlineData(" nightjar ", true)]
    [InlineData("ＮＩＧＨＴＪＡＲ", true)]
    [InlineData("NIGHTJAY", false)]
    [InlineData("NIGHT JAR", false)]
    [InlineData("", false)]
    public async Task TheBiggestTakesItsNameWhateverTheSizeOfTheLetters(string typed, bool isRight)
    {
        var form = Draw(p => p.Add(f => f.Loses, ["2,310 scores in three mixes"]).Add(f => f.TypeToAgree, "NIGHTJAR"));
        Assert.Equal("Type NIGHTJAR to confirm", form.Find(".agree label").TextContent.Trim());
        Assert.Equal(("NIGHTJAR", "no"), (form.Find(".agree label b").TextContent, form.Find(".agree label b").GetAttribute("translate")));

        await TypeAsync(form, typed);
        await Go(form).ClickAsync(new());

        Assert.Equal(isRight ? 1 : 0, _deleted);
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public async Task AWrongWordIsSaidOnLeavingAndGoneTheMomentItIsRight()
    {
        var form = Draw(p => p.Add(f => f.Loses, ["2,310 scores in three mixes"]).Add(f => f.TypeToAgree, "NIGHTJAR"));

        await WriteAsync(form, on: true);
        await TypeAsync(form, "NIGHTJAY");
        Assert.Empty(form.FindAll(".agree .error"));
        await WriteAsync(form, on: false);
        Assert.Equal("That isn’t NIGHTJAR.", form.Find(".agree .error").TextContent.Trim());

        await WriteAsync(form, on: true);
        await TypeAsync(form, "nightjar");
        Assert.Empty(form.FindAll(".agree .error"));
        await WriteAsync(form, on: false, byEnter: true);
        Assert.Equal(0, _deleted);
    }

    [Fact]
    [Trait("Verifies", "LIB-022")]
    public async Task ANewPickEmptiesTheWordToo()
    {
        var form = Draw(p => p.Add(f => f.Loses, ["388 XX scores"]).Add(f => f.TypeToAgree, "NIGHTJAR"));
        await TypeAsync(form, "NIGHTJAR");

        form.SetParametersAndRender(p => p.Add(f => f.Loses, ["402 XX scores"]));

        Assert.Equal(("", "true"), (Agree(form).GetAttribute("value"), Go(form).GetAttribute("aria-disabled")));
    }

    [Fact]
    public async Task WhileItHappensTheRestIsOffAndOnePressIsOneDeletion()
    {
        var deleting = new TaskCompletionSource();
        _delete = () => deleting.Task;
        var form = Draw(p => p.Add(f => f.Loses, ["388 XX scores"]).AddChildContent("A pick"));
        await TickAsync(form);

        var pressed = Go(form).ClickAsync(new());
        Assert.Equal(("true", true, true), (Go(form).GetAttribute("aria-busy"), form.Find(".what").HasAttribute("inert"), form.Find(".agree").HasAttribute("inert")));
        await Go(form).ClickAsync(new());
        deleting.SetResult();
        await pressed;

        Assert.Equal(1, _deleted);
        Assert.False(form.Find(".what").HasAttribute("inert"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ADeletionThatFailsSaysSoAndTheAgreementStays(bool isThrown)
    {
        var form = Draw(p => p.Add(f => f.Loses, ["388 XX scores"]));
        _delete = () =>
        {
            if (isThrown) throw new TimeoutException();
            form.SetParametersAndRender(p => p.Add(f => f.Error, "Couldn’t delete them all. Press again for the rest."));
            return Task.CompletedTask;
        };
        await TickAsync(form);

        await Go(form).ClickAsync(new());

        Assert.Equal(isThrown ? "That didn’t work." : "Couldn’t delete them all. Press again for the rest.", form.Find(".foot > .error").TextContent.Trim());
        Assert.Equal((null, null), (Go(form).GetAttribute("aria-disabled"), Go(form).GetAttribute("aria-busy")));
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void ItIsNamedByItsTitleAndSoIsWhatThereIsToPick()
    {
        var form = Draw(p => p.AddChildContent("A pick"));

        var title = form.Find("h2").Id;
        Assert.Equal((title, title), (form.Find("section").GetAttribute("aria-labelledby"), form.Find(".what").GetAttribute("aria-labelledby")));
    }

    private IRenderedComponent<DangerForm> Draw(Action<ComponentParameterCollectionBuilder<DangerForm>> more) => RenderComponent<DangerForm>(p =>
    {
        p.Add(f => f.Title, "Delete scores").Add(f => f.Agree, "I know these scores can’t come back.").Add(f => f.Yes, "Delete 1,592 scores").Add(f => f.OnConfirm, () =>
        {
            _deleted++;
            return _delete();
        });
        more(p);
    });

    private static AngleSharp.Dom.IElement Go(IRenderedFragment form) => form.Find(".foot > .piu-btn");

    private static AngleSharp.Dom.IElement Agree(IRenderedFragment form) => form.Find(".agree input");

    private static Task TickAsync(IRenderedFragment form) => Agree(form).ChangeAsync(new() { Value = true });

    private static Task TypeAsync(IRenderedFragment form, string text) => Agree(form).ChangeAsync(new() { Value = text });

    private static Task WriteAsync(IRenderedFragment form, bool on, bool byEnter = false) => Agree(form).TriggerEventAsync("onwriting", new WritingEventArgs { On = on, ByEnter = byEnter });
}
