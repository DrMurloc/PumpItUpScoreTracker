using ScoreTracker.ChartComments.Domain;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class CommentDisplayResolutionTests
{
    private static readonly string[] FullSet = { "en-US", "es-ES", "fr-FR", "pt-BR" };

    [Theory]
    [InlineData("es-MX", "es")]
    [InlineData("es-ES", "es")]
    [InlineData("en-ZW", "en")]
    [InlineData("ko-KR", "ko")]
    [Trait("Verifies", "CXLATE-007")]
    public void OwnLanguageMeansTheOriginalWhateverTheRegion(string reader, string source)
    {
        var resolution = CommentDisplayResolution.Resolve(reader, null, source, FullSet, false);

        Assert.Null(resolution.RenderingLocale);
        Assert.False(resolution.Pending);
    }

    [Fact]
    [Trait("Verifies", "CXLATE-007")]
    public void APickIsTotalAndReadsEvenYourOwnLanguageComments()
    {
        Assert.Equal("en-US",
            CommentDisplayResolution.Resolve("es-MX", "en-US", "es", FullSet, false).RenderingLocale);
    }

    [Fact]
    [Trait("Verifies", "CXLATE-007")]
    public void ACommentAlreadyInThePickedLanguageIsTheOriginalUnbadged()
    {
        var resolution = CommentDisplayResolution.Resolve("en-US", "es-ES", "es", FullSet, false);

        Assert.Null(resolution.RenderingLocale);
        Assert.False(resolution.Pending);
    }

    [Fact]
    [Trait("Verifies", "CXLATE-009")]
    public void APickedLanguageStillPendingShowsQueuedNotTheReadersMapping()
    {
        var resolution = CommentDisplayResolution.Resolve("en-US", "es-ES", null,
            System.Array.Empty<string>(), true);

        Assert.Null(resolution.RenderingLocale);
        Assert.True(resolution.Pending);
    }

    [Theory]
    [InlineData("es-MX", "es-ES")]
    [InlineData("es-ES", "es-ES")]
    [InlineData("en-US", "en-US")]
    [InlineData("en-ZW", "en-US")]
    [InlineData("pt-BR", "pt-BR")]
    [Trait("Verifies", "CXLATE-007")]
    public void AForeignCommentMapsToTheReadersLanguage(string reader, string expected)
    {
        Assert.Equal(expected,
            CommentDisplayResolution.Resolve(reader, null, "ko", FullSet, false).RenderingLocale);
    }

    [Theory]
    [InlineData("ja-JP")]
    [InlineData("it-IT")]
    [Trait("Verifies", "CXLATE-007")]
    public void NoMatchMeansTheOriginalNotEnglish(string reader)
    {
        var resolution = CommentDisplayResolution.Resolve(reader, null, "ko", FullSet, false);

        Assert.Null(resolution.RenderingLocale);
        Assert.False(resolution.Pending);
    }

    [Fact]
    [Trait("Verifies", "CXLATE-007")]
    public void TheStoredPickIsHowAJapaneseReaderOptsIntoEnglish()
    {
        Assert.Equal("en-US",
            CommentDisplayResolution.Resolve("ja-JP", "en-US", "ko", FullSet, false).RenderingLocale);
    }

    [Fact]
    [Trait("Verifies", "CXLATE-009")]
    public void PendingBelongsOnlyToAReaderWhoseRenderingIsComing()
    {
        var none = System.Array.Empty<string>();

        Assert.True(CommentDisplayResolution.Resolve("es-MX", null, null, none, true).Pending);
        Assert.False(CommentDisplayResolution.Resolve("ja-JP", null, null, none, true).Pending);
        Assert.True(CommentDisplayResolution.Resolve("ja-JP", "en-US", null, none, true).Pending);
        Assert.False(CommentDisplayResolution.Resolve("es-MX", null, null, none, false).Pending);
    }

    [Fact]
    public void ACallerWithoutALocaleReadsOriginalsOnly()
    {
        var resolution = CommentDisplayResolution.Resolve(null, null, "ko", FullSet, true);

        Assert.Null(resolution.RenderingLocale);
        Assert.False(resolution.Pending);
    }
}
