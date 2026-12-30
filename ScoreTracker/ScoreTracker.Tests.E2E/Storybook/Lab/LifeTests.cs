namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class LifeTests(StorybookFixture storybook) : LabTest(storybook)
{
    [Theory]
    [InlineData("es-ES", true)]
    [InlineData("es-ES", false)]
    [InlineData("en-ZW", true)]
    public async Task WhatHappenedAndTheLevelNeverTouch(string language, bool isPhone)
    {
        await OpenAsync($"Life?language={language}", Engine.Chrome, isPhone);

        var apart = await Page.EvaluateAsync<double[]>("[...document.querySelectorAll('.piu-life dd:has(> .now)')].map(row => row.querySelector('.now').getBoundingClientRect().left - row.querySelector('.piu-tag').getBoundingClientRect().right)");

        Assert.Equal(3, apart.Length);
        Assert.All(apart, gap => Assert.InRange(gap, 4, 80));
    }
}
