using System.Globalization;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.ToolCode;

namespace ScoreTracker.Tests.Api.ToolGuides;

public sealed class ToolGuideTests
{
    private const string Site = "https://piu.example";

    private static readonly DateTimeOffset Now = new(2026, 12, 27, 15, 30, 0, TimeSpan.Zero);
    private static readonly ApiKeyRecord Laptop = AKey("my laptop", "41ab", null);
    private static readonly ApiKeyRecord Production = AKey("production", "9f3e", new DateTimeOffset(2027, 2, 12, 9, 0, 0, TimeSpan.Zero));

    private static readonly ToolRecord Almanac = new(Guid.Parse("7f3d9a52-6c1e-4b08-9d24-5a1c8e60b7f3"), Guid.Parse("c5a0f1d8-2b7e-4963-8e15-90d4b3a6c271"), "NIGHTJAR", "Arrow Almanac",
        "What to play next", "https://almanac.example", ToolVisibility.Private, true, WebhookMode.ScorePush, "https://hooks.almanac.example/piu", [MixEnum.Phoenix2], 1116, Now.AddMonths(-4), null, null,
        Now.AddMonths(-2), null, true, true, null, null, Now.AddMonths(-4), true, null, null, ToolKind.Integrated, true, true);

    private static ApiKeyRecord AKey(string name, string last4, DateTimeOffset? expires, bool isRevoked = false) => new(Guid.NewGuid(), name, last4, Now.AddMonths(-3), expires, null, isRevoked);

    private static string Written(ToolRecord tool, SampleLanguage language, params ApiKeyRecord[] keys) => ToolGuide.For(AboutTheTool.Of(tool, keys, Site, Now), language, "(the endpoints)");

    private static string Approved(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Goldens", "tool-guide", name)).ReplaceLineEndings("\n");

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    [Trait("Verifies", "CONSOLE-024")]
    public void ForAToolThatGetsScoresItHoldsItsSettingsTheRulesAndBothSamples()
    {
        Assert.Equal(Approved("score-push.python.md"), Written(Almanac, SampleLanguage.Python, Laptop, Production));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    [Trait("Verifies", "CONSOLE-024")]
    public void ForAPlayerPingItSaysThatNothingIsSentBeforeTheServerIsVerified()
    {
        var tool = Almanac with { WebhookMode = WebhookMode.PlayerPing, AcceptsAllToolsShare = false, ConnectedPlayers = 1, WebhookUrlVerifiedAt = null, Mixes = [MixEnum.Rise, MixEnum.Phoenix2] };

        Assert.Equal(Approved("player-ping.typescript.md"), Written(tool, SampleLanguage.TypeScript, Production));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    [Trait("Verifies", "CONSOLE-024")]
    public void ForTheSessionItSaysWhatASessionIsAndLeavesOutTheScores()
    {
        var tool = Almanac with { WebhookMode = WebhookMode.PiuGameSession, ConnectedPlayers = 2, Mixes = [] };

        Assert.Equal(Approved("session.java.md"), Written(tool, SampleLanguage.Java, Production with { ExpiresAt = Now }));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    [Trait("Verifies", "CONSOLE-024")]
    public void ForAToolMadeYesterdayItSaysWhatIsNotThereYet()
    {
        var tool = Almanac with { WebhookMode = WebhookMode.None, WebhookUrl = null, WebhookUrlVerifiedAt = null, HasOutboundHeaderValue = false, ConnectedPlayers = 0, Mixes = [] };

        Assert.Equal(Approved("made-yesterday.csharp.md"), Written(tool, SampleLanguage.CSharp));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    public void ItIsTheSameForAReaderOfAnyLanguage()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            Assert.Equal(Approved("score-push.python.md"), Written(Almanac, SampleLanguage.Python, Laptop, Production));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-027")]
    [InlineData("https://hooks.almanac.example/piu?token=not-for-you")]
    [InlineData("https://hooks.almanac.example/piu#not-for-you")]
    [InlineData("https://not-for-you:not-for-you@hooks.almanac.example/piu?token=not-for-you&other=not-for-you#not-for-you")]
    public void AnAddressIsCutAndNothingThatWasInItIsLeft(string address)
    {
        foreach (var language in SampleLanguages.All)
        {
            var guide = Written(Almanac with { WebhookUrl = address }, language, Production);

            Assert.DoesNotContain("not-for-you", guide);
            Assert.Contains("- **Deliveries:** Score Push to `https://hooks.almanac.example/piu`, verified", guide);
        }
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    public void ARevokedKeyIsNotNamed()
    {
        var guide = Written(Almanac, SampleLanguage.Python, AKey("lost", "dead", null, true), Production);

        Assert.DoesNotContain("lost", guide);
        Assert.DoesNotContain("dead", guide);
        Assert.Contains("Bearer piu_scores_live_…9f3e", guide);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-027")]
    [InlineData("One\r\n\r\n## Two", @"One \#\# Two")]
    [InlineData("a\u2028b\u0085c\0d", "a b c d")]
    [InlineData("[x](https://evil.example) <img src=x> `y` **z** _w_ &#10;", @"\[x\](https://evil.example) \<img src=x\> \`y\` \*\*z\*\* \_w\_ \&\#10;")]
    [InlineData(@"back\slash", @"back\\slash")]
    [InlineData("Café 스텝/“quoted” 'n' \"q\"", "Café 스텝/“quoted” 'n' \"q\"")]
    public void WhatSomebodyTypedStaysWordsOnItsOwnLine(string typed, string stands)
    {
        var lines = Written(Almanac with { Name = typed }, SampleLanguage.Python, AKey(typed, "9f3e", null)).Split('\n');

        Assert.Equal($"# {stands}: building on PIU Scores", lines[0]);
        Assert.Contains($"- **Keys:** {stands} (…9f3e, never expires).", lines);
        Assert.Equal(Approved("score-push.python.md").Split('\n').Length, lines.Length);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-027")]
    [InlineData("Arrow Almanac", "arrow-almanac-piu-scores.md")]
    [InlineData("  ../..\\etc/passwd\r\n\"x\"; y=z  ", "etc-passwd-x-y-z-piu-scores.md")]
    [InlineData("Café №5", "cafe-no5-piu-scores.md")]
    [InlineData("스텝", "tool-piu-scores.md")]
    [InlineData("***", "tool-piu-scores.md")]
    public void TheFileIsNamedAfterTheTool(string tool, string file)
    {
        Assert.Equal(file, ToolGuide.FileNameFor(tool));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-024")]
    [InlineData(null, "/hooks/piu")]
    [InlineData("https://almanac.example", "/")]
    [InlineData("https://almanac.example/a/b?c=d", "/a/b")]
    [InlineData("https://almanac.example/\"); x(\"", "/%22);%20x(%22")]
    public void ASamplesPathIsTheOneOfTheToolsServer(string? address, string path)
    {
        var values = CodeValues.Of(Almanac with { WebhookUrl = address }, [], Site);

        Assert.Equal((path, "piu_scores_live_…"), (values.Path, values.Key));
        Assert.Contains($"app.post(\"{path}\", express.json()", CodeSamples.ThatReceives(SampleLanguage.TypeScript, values));
        Assert.Contains($"[Route(\"{path[1..]}\")]", CodeSamples.ThatReceives(SampleLanguage.CSharp, values));
    }
}
