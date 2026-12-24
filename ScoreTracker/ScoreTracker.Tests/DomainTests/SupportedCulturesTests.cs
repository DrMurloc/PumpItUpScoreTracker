using ScoreTracker.Domain.Records;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class SupportedCulturesTests
{
    [Theory]
    [InlineData("en-US")]
    [InlineData("es-MX")]
    [InlineData("es-ES")]
    [InlineData("pt-BR")]
    [InlineData("ko-KR")]
    [InlineData("ja-JP")]
    [InlineData("fr-FR")]
    [InlineData("it-IT")]
    [InlineData("en-ZW")]
    [Trait("Verifies", "LANG-006")]
    public void ExactlySupportedTagsResolveToThemselves(string tag)
    {
        Assert.Equal(tag, SupportedCultures.ResolveClosest(tag));
    }

    [Theory]
    [InlineData("EN-us", "en-US")]
    [InlineData("ko-kr", "ko-KR")]
    [InlineData("  ja-JP  ", "ja-JP")]
    [Trait("Verifies", "LANG-006")]
    public void MatchingIgnoresCasingAndSurroundingWhitespace(string tag, string expected)
    {
        Assert.Equal(expected, SupportedCultures.ResolveClosest(tag));
    }

    [Theory]
    [InlineData("en", "en-US")]
    [InlineData("es", "es-ES")]
    [InlineData("pt", "pt-BR")]
    [InlineData("ko", "ko-KR")]
    [InlineData("ja", "ja-JP")]
    [InlineData("fr", "fr-FR")]
    [InlineData("it", "it-IT")]
    [Trait("Verifies", "LANG-006")]
    [Trait("Verifies", "BOT-007")]
    public void BareLanguageSubtagsResolveToTheirCatalogue(string tag, string expected)
    {
        Assert.Equal(expected, SupportedCultures.ResolveClosest(tag));
    }

    [Theory]
    [InlineData("es-GQ", "es-ES")]
    [InlineData("es-PH", "es-ES")]
    [InlineData("pt-PT", "pt-BR")]
    [InlineData("fr-CA", "fr-FR")]
    [InlineData("en-GB", "en-US")]
    [InlineData("en-AU", "en-US")]
    [InlineData("ja-Latn-JP", "ja-JP")]
    [Trait("Verifies", "LANG-006")]
    [Trait("Verifies", "BOT-007")]
    public void UnlistedRegionsResolveToTheirLanguagesCatalogue(string tag, string expected)
    {
        Assert.Equal(expected, SupportedCultures.ResolveClosest(tag));
    }

    [Theory]
    [InlineData("es-CL")]
    [InlineData("es-PE")]
    [InlineData("es-AR")]
    [InlineData("es-CO")]
    [InlineData("es-BO")]
    [InlineData("es-US")]
    [InlineData("es-419")]
    [InlineData("ES-pe")]
    [InlineData("es-Latn-PE")]
    [Trait("Verifies", "LANG-006")]
    [Trait("Verifies", "BOT-007")]
    public void SpanishFromLatinAmericaResolvesToMexicos(string tag)
    {
        Assert.Equal("es-MX", SupportedCultures.ResolveClosest(tag));
    }

    [Theory]
    [InlineData("zz-ZZ")]
    [InlineData("de")]
    [InlineData("zh-CN")]
    [InlineData("*")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("-")]
    [InlineData("---")]
    [InlineData("!!!")]
    [InlineData("1234")]
    [InlineData("a-very-long-nonsense-tag-that-is-not-a-language")]
    [Trait("Verifies", "LANG-006")]
    [Trait("Verifies", "BOT-007")]
    public void UnplaceableTagsResolveToNullWithoutThrowing(string? tag)
    {
        Assert.Null(SupportedCultures.ResolveClosest(tag));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("en-GB")]
    [InlineData("en-AU")]
    [InlineData("zw")]
    [Trait("Verifies", "LANG-006")]
    public void MurlocIsNeverAFallback(string tag)
    {
        Assert.NotEqual("en-ZW", SupportedCultures.ResolveClosest(tag));
    }

    [Fact]
    public void EveryResolvedCultureIsItselfSupported()
    {
        var probes = new[]
        {
            "en", "es", "pt", "ko", "ja", "fr", "it",
            "es-CL", "pt-PT", "fr-CA", "en-GB", "ja-Latn-JP", "es-419"
        };

        foreach (var probe in probes)
        {
            var resolved = SupportedCultures.ResolveClosest(probe);
            Assert.NotNull(resolved);
            Assert.True(SupportedCultures.IsSupported(resolved),
                $"'{probe}' resolved to '{resolved}', which is not a supported culture.");
        }
    }
}
