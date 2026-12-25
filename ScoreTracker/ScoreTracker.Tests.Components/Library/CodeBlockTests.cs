using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class CodeBlockTests : ComponentTestBase
{
    private const string Token = "piu_example_not_a_key";

    [Fact]
    public void ItsTextIsNamedShownAsItIsAndCopied()
    {
        var code = RenderComponent<CodeBlock>(p => p.Add(c => c.Label, "Webhook address").Add(c => c.Text, "{ \"a\": 1,\n  \"b\": \"<i>\" }").Add(c => c.Lines, 10));
        var text = code.Find("pre");

        Assert.Equal("Webhook address", code.Find($"#{text.GetAttribute("aria-labelledby")}").TextContent);
        Assert.Equal("{ \"a\": 1,\n  \"b\": \"<i>\" }", code.Find("pre > code").TextContent);
        Assert.Equal(("{ \"a\": 1,\n  \"b\": \"<i>\" }", "Copied"), (code.Find("[data-copy]").GetAttribute("data-copy"), code.Find("[data-copy]").GetAttribute("data-said")));
        Assert.Equal("--lines:10", code.Find("figure").GetAttribute("style"));
        Assert.Single(code.FindAll("button"));
    }

    [Fact]
    public async Task ASecretIsNotInThePageUntilItIsAskedForAndGoesAgain()
    {
        var code = Secret();
        Assert.DoesNotContain(Token, code.Markup);
        Assert.Equal("Hidden", code.Find("pre [role=img]").GetAttribute("aria-label"));

        await Button(code, "Show").ClickAsync(new MouseEventArgs());
        Assert.Equal(Token, code.Find("pre > code").TextContent);
        Assert.Equal(("true", code.Find("pre").Id), (Button(code, "Hide").GetAttribute("aria-expanded"), Button(code, "Hide").GetAttribute("aria-controls")));
        Assert.Equal(Token, Button(code, "Copy").GetAttribute("data-copy"));

        await Button(code, "Hide").ClickAsync(new MouseEventArgs());
        Assert.DoesNotContain(Token, code.Markup);
    }

    [Fact]
    public async Task CopyHandsAHiddenSecretToTheScriptForAMomentAndTakesItAwayAgain()
    {
        var seen = new List<string>();
        var code = Secret();
        code.OnMarkupUpdated += (_, _) => seen.Add(code.Markup);

        await Button(code, "Copy").ClickAsync(new MouseEventArgs());

        Assert.Contains(seen, markup => markup.Contains($"<data value=\"{Token}\" hidden", StringComparison.Ordinal));
        Assert.DoesNotContain(Token, code.Markup);
        Assert.Equal("Hidden", code.Find("pre [role=img]").GetAttribute("aria-label"));
    }

    [Fact]
    public async Task AnotherSecretStartsHiddenWhateverWasShownBeforeIt()
    {
        var code = Secret();
        await Button(code, "Show").ClickAsync(new MouseEventArgs());

        code.SetParametersAndRender(p => p.Add(c => c.Text, "piu_example_another"));

        Assert.DoesNotContain("piu_example", code.Markup);
    }

    [Fact]
    public async Task OneThatIsShownOnceSaysSoUntilItIsSaved()
    {
        var kept = 0;
        var code = RenderComponent<CodeBlock>(p => p.Add(c => c.Label, "Your new key").Add(c => c.Text, Token).Add(c => c.Secret, true).Add(c => c.Once, true)
            .Add(c => c.OnKept, EventCallback.Factory.Create(this, () => kept++)));

        Assert.Equal("This is the only time you’ll see it.", code.Find(".once > p").TextContent);
        await code.Find(".once > .piu-btn").ClickAsync(new MouseEventArgs());
        Assert.Equal(1, kept);
    }

    private IRenderedComponent<CodeBlock> Secret() => RenderComponent<CodeBlock>(p => p.Add(c => c.Label, "Your token").Add(c => c.Text, Token).Add(c => c.Secret, true));

    private static AngleSharp.Dom.IElement Button(IRenderedFragment code, string words) => code.FindAll("figcaption > button").Single(button => button.TextContent == words);
}
