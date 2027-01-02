using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.ChartList;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class FilterDrawerWordsTests : RecapTestBase
{
    [Theory]
    [Trait("Verifies", "CHLIST-016")]
    [InlineData("en-US", FilterKind.Type, "Single, Co-op, Half-Double")]
    [InlineData("ja-JP", FilterKind.Type, "シングル, CO-OP, ハーフダブル")]
    [InlineData("ja-JP", FilterKind.Skill, "捻りなしラン")]
    [InlineData("es-ES", FilterKind.PassDifficulty, "Sobrevalorado, Muy fácil, Fácil, Medio, Difícil, Muy difícil, Infravalorado/a")]
    [InlineData("ja-JP", FilterKind.SongType, "アーケード, ショートカット, フルソング, リミックス")]
    [InlineData("pt-BR", FilterKind.SavedIn, "Pendentes, Favoritos")]
    public void AChoiceIsCalledWhatTheSiteCallsItInTheReadersLanguage(string language, FilterKind kind, string called)
    {
        In(language);
        var words = new FilterDrawerWords(Services.GetRequiredService<IStringLocalizer<App>>(), [MixEnum.Phoenix2]);
        var options = new AMixToFilter().With("Slam S20", skills: ["Runs Without Twists"], passDifficulty: TierListCategory.Hard).With("Slam HD12", "Slam CoOp2")
            .Options("", how: asked => asked with { Open = Enum.GetValues<FilterPart>() });

        var choices = options.Choices.Single(each => each.Kind == kind).All;

        Assert.Equal(called, string.Join(", ", choices.Where(choice => kind != FilterKind.Skill || choice.Count > 0).Select(choice => words.Of(kind, choice))));
    }
}
