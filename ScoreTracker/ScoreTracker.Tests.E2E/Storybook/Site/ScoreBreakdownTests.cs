using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web.Services.ScoreCalculator;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class ScoreBreakdownTests(StorybookFixture storybook) : LabTest(storybook)
{
    [Theory]
    [Trait("Verifies", "PSCALC-008")]
    [Trait("Verifies", "PSCALC-022")]
    [InlineData(Engine.Chrome)]
    public async Task APlaysJudgmentsCountToTheNextLetterOnItsMixesCutoffs(Engine engine)
    {
        await OpenAsync("Rows", engine);

        Assert.StartsWith("How close? · 7,600 points Get a SS with 8 more Perfects,", await NextLetterAsync(new { p = 789, gr = 29, gd = 10, bd = 3, m = 7, c = 367, score = 962_400 }));
        Assert.Equal("This is the best grade there is.", await NextLetterAsync(new { p = 1266, gr = 8, gd = 0, bd = 0, m = 0, c = 1274, score = 997_500 }));

        Task<string> NextLetterAsync(object play) => Page.EvaluateAsync<string>("""
            async ([constants, mix, play]) => {
              const { createScoreBreakdown } = await import('/js/score-breakdown.js'), next = document.createElement('div');
              createScoreBreakdown(JSON.parse(constants), mix, 'en-US').renderNextLetter(next, play, {
                label: 'How close?', points: '{0} points ', best: 'This is the best grade there is.', get: 'Get a {0} with', morePerfects: '{0} more Perfects', fewerMisses: '{0} fewer Misses', fewerBads: '{0} fewer Bads', fewerGoods: '{0} fewer Goods', fewerGreats: '{0} fewer Greats', moreCombo: '{0} more Combo'
              });
              return next.textContent;
            }
            """, new object[] { ScoreCalculatorModel.EngineConstantsJsonFor(MixEnum.Rise), nameof(MixEnum.Rise), play });
    }
}
