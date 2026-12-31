using ScoreTracker.Domain.Records;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DetailsWordsTests(StorybookFixture storybook) : LabTest(storybook)
{
    [Fact]
    public async Task OnAPhoneTheRowUnderTheVideoIsOneLineAndEveryTabIsInViewInEveryLanguage()
    {
        await OpenAsync("DetailsWords", Engine.Chrome, phone: true);
        var tooLong = new List<string>();
        foreach (var language in SupportedCultures.Codes())
        {
            await Page.GotoAsync($"/Lab/DetailsWords?language={language}");
            if (await Page.EvaluateAsync<bool>("(ends => ends.offsetHeight > 1.5 * parseFloat(getComputedStyle(ends).lineHeight))(document.querySelector('.ends'))")) tooLong.Add($"{language}: the row");
            if (await Page.EvaluateAsync<bool>("(tabs => tabs.scrollWidth > tabs.clientWidth)(document.querySelector('.piu-tabs'))")) tooLong.Add($"{language}: the tabs");
        }

        Assert.Empty(tooLong);
    }
}
