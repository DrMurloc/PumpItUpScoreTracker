namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class ChartDetailsScriptTests(StorybookFixture storybook) : LabTest(storybook)
{
    [Theory]
    [Trait("Verifies", "DETAILS-017")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, true)]
    [InlineData(Engine.Safari, false)]
    public async Task AChartSteppedIntoBeginsAtItsTopAndTheWayBackIsWhereTheReaderWasOnTheSameRow(Engine engine, bool isPhone)
    {
        await OpenAsync("ChartBeside", engine, isPhone);
        await OpenDialogAsync("chart");
        await Box("kugutsu").ScrollIntoViewIfNeededAsync();
        var top = await CallAsync<double>("topOf(about)");
        Assert.True(top > 500);

        await CallAsync<object>("landAt(about, 0, null)");
        await ExpectFocusAsync("chart-t");
        Assert.True(await Page.EvaluateAsync<bool>("[...document.querySelectorAll('#chart > .body, #chart .column')].every(pane => pane.scrollTop === 0)"));

        await CallAsync<object>($"landAt(about, {FormattableString.Invariant($"{top}")}, 'kugutsu')");
        await ExpectFocusAsync("kugutsu");
        Assert.Equal(top, await CallAsync<double>("topOf(about)"));

        await CallAsync<object>("landAt(about, 0, 'a chart that is not among them')");
        await ExpectFocusAsync("chart-t");
    }

    private Task<T> CallAsync<T>(string what) => Page.EvaluateAsync<T>($"async () => {{ const about = document.querySelector('.cd-about'); return (await import('/js/chart-details.js')).{what}; }}");
}
