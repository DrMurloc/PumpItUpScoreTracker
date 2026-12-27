using System.Diagnostics;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.Tests.ArchitectureTests;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class TextFieldTests : ComponentTestBase
{
    private const string Secret = "murloc-not-a-secret";

    private readonly List<string> _heard = [];

    public TextFieldTests()
    {
        this.RenderInteractive();
    }

    [Theory]
    [InlineData(TextType.Text, "text", null, null)]
    [InlineData(TextType.Search, "search", null, "false")]
    [InlineData(TextType.Secret, "password", null, "false")]
    [InlineData(TextType.Email, "email", "email", "false")]
    [InlineData(TextType.Url, "url", "url", "false")]
    public void EachKindBringsItsKeysAndTellsPasswordManagersThatItIsNoLogin(TextType kind, string type, string? keys, string? spellcheck)
    {
        var box = Draw(p => p.Add(f => f.InputType, kind)).Find("input");

        Assert.Equal((type, keys, spellcheck, "off"), (box.GetAttribute("type"), box.GetAttribute("inputmode"), box.GetAttribute("spellcheck"), box.GetAttribute("autocomplete")));
    }

    [Fact]
    [Trait("Verifies", "LIB-018")]
    public async Task ThePageHearsTheTextAndHandingItBackWritesNothing()
    {
        var field = Draw(p => p.Add(f => f.Value, "ni"));

        await TypeAsync(field, "night");
        await TypeAsync(field, "nights");
        field.SetParametersAndRender(p => p.Add(f => f.Value, "night"));

        Assert.Equal(["night", "nights"], _heard);
        Assert.Equal(("nights", "1", "2"), (TextIn(field), field.Find("input").GetAttribute("data-put"), field.Find("input").GetAttribute("data-heard")));
    }

    [Fact]
    public async Task WhatThePageItselfPutsInTheBoxComesAndTheSameAgainAfterMoreTypingToo()
    {
        var field = Draw(p => p.Add(f => f.Value, "night"));

        field.SetParametersAndRender(p => p.Add(f => f.Value, ""));
        Assert.Equal("", TextIn(field));

        await TypeAsync(field, "odin");
        field.SetParametersAndRender(p => p.Add(f => f.Value, "odin"));
        field.SetParametersAndRender(p => p.Add(f => f.Value, ""));
        Assert.Equal("", TextIn(field));
        Assert.Equal("3", field.Find("input").GetAttribute("data-put"));
    }

    [Fact]
    [Trait("Verifies", "LIB-018")]
    public async Task WhatThePageWritesWaitsUntilTheReaderHasStoppedAndMoreLettersTakeItsPlace()
    {
        var field = Draw(_ => { });
        await WriteAsync(field, on: true);
        await TypeAsync(field, "bay ");
        field.SetParametersAndRender(p => p.Add(f => f.Value, "BAY"));
        Assert.Equal(("bay ", "1"), (TextIn(field), field.Find("input").GetAttribute("data-put")));

        await TypeAsync(field, "bay area");
        await WriteAsync(field, on: false);
        Assert.Equal(("bay area", "1"), (TextIn(field), field.Find("input").GetAttribute("data-put")));

        await WriteAsync(field, on: true);
        field.SetParametersAndRender(p => p.Add(f => f.Value, "BAY AREA"));
        await WriteAsync(field, on: false);
        Assert.Equal(("BAY AREA", "2"), (TextIn(field), field.Find("input").GetAttribute("data-put")));
    }

    [Fact]
    public async Task ATextThatIsHeardTwiceIsToldOnce()
    {
        var field = Draw(_ => { });

        await TypeAsync(field, "odin");
        await TypeAsync(field, "odin");

        Assert.Equal(["odin"], _heard);
        Assert.Equal("2", field.Find("input").GetAttribute("data-heard"));
    }

    [Fact]
    public async Task WhatIsWrongWaitsUntilTheReaderHasLeftTheBox()
    {
        var field = Draw(p => p.Add(f => f.Note, "A link."));

        await WriteAsync(field, on: true);
        field.SetParametersAndRender(p => p.Add(f => f.Error, "Start it with https://."));
        Assert.Empty(field.FindAll(".error"));
        Assert.False(field.Find(".piu-field").HasAttribute("data-error"));

        await WriteAsync(field, on: false);
        Assert.Equal("Start it with https://.", field.Find(".error").TextContent.Trim());
        Assert.Equal((field.Find(".error").Id, "true"), (field.Find("input").GetAttribute("aria-describedby"), field.Find("input").GetAttribute("aria-invalid")));

        await WriteAsync(field, on: true);
        Assert.Single(field.FindAll(".error"));
        field.SetParametersAndRender(p => p.Add(f => f.Error, null));
        Assert.Empty(field.FindAll(".error"));
        field.SetParametersAndRender(p => p.Add(f => f.Error, "Start it with https://."));
        Assert.Empty(field.FindAll(".error"));
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public async Task ATextNoMessageCanCarrySaysByHowMuchItIsTooLongOnceTheReaderHasLeftUntilItFits()
    {
        var entered = 0;
        var field = Draw(p => p.Add(f => f.Note, "Only you can read it.").Add(f => f.OnEnter, EventCallback.Factory.Create(this, () => entered++)));

        await WriteAsync(field, on: true, tooMany: 24_000);
        Assert.Empty(field.FindAll(".error"));
        await field.Find("input").TriggerEventAsync("onwriting", new WritingEventArgs { ByEnter = true, TooMany = 24_000 });
        Assert.Equal("That’s 24,000 letters too many.", field.Find(".error").TextContent.Trim());
        Assert.Equal((true, "true"), (field.Find(".piu-field").HasAttribute("data-error"), field.Find("input").GetAttribute("aria-invalid")));

        await WriteAsync(field, on: true, tooMany: 1);
        Assert.Equal("That’s one letter too many.", field.Find(".error").TextContent.Trim());
        await TypeAsync(field, "It fits.");
        Assert.Empty(field.FindAll(".error"));
        Assert.Equal((0, "It fits."), (entered, Assert.Single(_heard)));
    }

    [Fact]
    [Trait("Verifies", "LIB-018")]
    public async Task AnAnswerToTheLettersBeforeATextThatIsTooLongIsNotPutOverIt()
    {
        var field = Draw(_ => { });
        await WriteAsync(field, on: true);
        await TypeAsync(field, "bay ");
        field.SetParametersAndRender(p => p.Add(f => f.Value, "BAY"));

        await WriteAsync(field, on: true, tooMany: 24_000);
        await WriteAsync(field, on: false, tooMany: 24_000);

        Assert.Equal(("bay ", "1"), (TextIn(field), field.Find("input").GetAttribute("data-put")));
    }

    [Fact]
    public async Task EnterReachesThePageInABoxOfOneLineOnly()
    {
        var entered = 0;
        var field = Draw(p => p.Add(f => f.OnEnter, EventCallback.Factory.Create(this, () => entered++)));
        Assert.True(field.Find("input").HasAttribute("data-enter"));

        await field.Find("input").TriggerEventAsync("onwriting", new WritingEventArgs { ByEnter = true });
        await field.Find("input").TriggerEventAsync("onwriting", new WritingEventArgs());
        Assert.Equal(1, entered);

        Assert.False(Draw(_ => { }).Find("input").HasAttribute("data-enter"));
        Assert.False(Draw(p => p.Add(f => f.Lines, 6).Add(f => f.OnEnter, EventCallback.Factory.Create(this, () => entered++))).Find("textarea").HasAttribute("data-enter"));
    }

    [Theory]
    [InlineData(449, true, null, "51 \u2060left")]
    [InlineData(450, false, null, "50 \u2060left")]
    [InlineData(500, false, null, "0 \u2060left")]
    [InlineData(512, false, "", "12 over")]
    public void TheCountComesNearTheEndAndSaysByHowMuchATextIsTooLong(int letters, bool hidden, string? over, string words)
    {
        var field = Draw(p => p.Add(f => f.Lines, 6).Add(f => f.MaxLength, 500).Add(f => f.Value, new string('x', letters)));
        var count = field.Find(".count");

        Assert.Equal((hidden, over, words), (count.HasAttribute("hidden"), count.GetAttribute("data-over"), count.TextContent));
        Assert.Equal(letters, TextIn(field, "textarea")!.Length);
        Assert.False(field.Find("textarea").HasAttribute("maxlength"));
    }

    [Fact]
    public void TheCountOfLettersHasATextOfItsOwn()
    {
        var words = Draw(p => p.Add(f => f.MaxLength, 32)).Find(".count").GetAttribute("data-words")!.Split('|');
        var taken = SourceTree.ReadAllText("ScoreTracker/ScoreTracker/Resources/App.en-US.resx");

        Assert.All(words, each => Assert.DoesNotContain($"<data name=\"{each}\"", taken, StringComparison.Ordinal));
        Assert.DoesNotContain("{0}\u00a0left", words);
    }

    [Fact]
    public async Task TheCountStaysAsTheScriptLeftItWhileTheReaderTypes()
    {
        var field = Draw(p => p.Add(f => f.MaxLength, 32).Add(f => f.Value, "Doubles grind of the year"));
        var before = field.Find(".count").OuterHtml;

        await TypeAsync(field, "Doubles grind of the years");
        Assert.Equal(before, field.Find(".count").OuterHtml);

        field.SetParametersAndRender(p => p.Add(f => f.Value, ""));
        Assert.True(field.Find(".count").HasAttribute("hidden"));
    }

    [Fact]
    public async Task ASearchSaysThatItIsBeingLookedUpOnlyWhenThePageTakesLongerThanAMoment()
    {
        var answer = new TaskCompletionSource();
        var field = RenderComponent<TextField>(p => p.Add(f => f.Label, "Song name").Add(f => f.InputType, TextType.Search).Add(f => f.ValueChanged, EventCallback.Factory.Create<string>(this, _ => answer.Task)));

        var sinceTyped = Stopwatch.StartNew();
        var typing = TypeAsync(field, "nigh");
        field.WaitForAssertion(() => Assert.Equal("true", field.Find(".piu-box").GetAttribute("aria-busy")));
        Assert.True(sinceTyped.ElapsedMilliseconds >= 400, $"It said so after {sinceTyped.ElapsedMilliseconds} ms.");
        Assert.Single(field.FindAll(".piu-box > .piu-pad"));

        answer.SetResult();
        await typing;
        Assert.False(field.Find(".piu-box").HasAttribute("aria-busy"));
        Assert.Empty(field.FindAll(".piu-pad"));
    }

    [Fact]
    public void ASecretIsNotInAPageThatArrivesWhole()
    {
        this.RenderStatic();
        var field = Draw(p => p.Add(f => f.InputType, TextType.Secret).Add(f => f.Value, Secret));

        Assert.DoesNotContain(Secret, field.Markup, StringComparison.Ordinal);
        Assert.Equal(["Show"], field.FindAll("button").Select(button => button.GetAttribute("aria-label")));
        Assert.Equal("night", TextIn(Draw(p => p.Add(f => f.Value, "night"))));
    }

    [Fact]
    public void WhatOnlyABoxCanHaveGoesToTheBoxAndTheRestStaysOnTheFrame()
    {
        var field = Draw(p => p.AddUnmatched("name", "email").AddUnmatched("autocomplete", "email").AddUnmatched("data-width", "half").AddUnmatched("id", "mail"));

        Assert.Equal(("email", "email"), (field.Find("input").GetAttribute("name"), field.Find("input").GetAttribute("autocomplete")));
        Assert.Equal(("half", "mail"), (field.Find(".piu-field").GetAttribute("data-width"), field.Find(".piu-field").Id));
        Assert.False(field.Find(".piu-field").HasAttribute("autocomplete"));
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void ASearchIsNamedByItsLabelAlsoWhereItIsNotDrawn()
    {
        var search = Draw(p => p.Add(f => f.InputType, TextType.Search));
        var text = Draw(_ => { });

        Assert.Empty(search.FindAll("label"));
        Assert.Equal(("Song name", "Song name"), (search.Find("input").GetAttribute("aria-label"), search.Find("input").GetAttribute("placeholder")));
        Assert.Equal((text.Find("input").Id, "Song name"), (text.Find("label").GetAttribute("for"), text.Find("label").TextContent));
    }

    private IRenderedComponent<TextField> Draw(Action<ComponentParameterCollectionBuilder<TextField>> more) => RenderComponent<TextField>(p =>
    {
        p.Add(f => f.Label, "Song name").Add(f => f.ValueChanged, EventCallback.Factory.Create<string>(this, _heard.Add));
        more(p);
    });

    private static Task TypeAsync(IRenderedFragment field, string text) => field.Find("input").ChangeAsync(new ChangeEventArgs { Value = text });

    private static Task WriteAsync(IRenderedFragment field, bool on, int tooMany = 0) => field.Find("input").TriggerEventAsync("onwriting", new WritingEventArgs { On = on, TooMany = tooMany });

    private static string? TextIn(IRenderedFragment field, string box = "input") => field.Find(box).GetAttribute("value");
}
