using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using ScoreTracker.Components;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Storybook;
using ScoreTracker.Web;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class FolderBarTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "FOLDER-006")]
    public void PassedChartsStandBestFirstInTheColorOfTheirGradeAndTheRestIsGrey()
    {
        var bar = Draw(10, [(PhoenixLetterGrade.A, 1), (PhoenixLetterGrade.SSS, 2), (PhoenixLetterGrade.AAA, 3)]);

        Assert.Equal(["--n:2;--c:var(--grade-sss)", "--n:3;--c:var(--grade-aaa)", "--n:1;--c:var(--grade-a)", "--n:4"], bar.FindAll(".strip > i").Select(part => part.GetAttribute("style")));
        Assert.Equal("rest", bar.FindAll(".strip > i")[^1].ClassName);
        Assert.Equal("10 charts. 2 SSS, 3 AAA, 1 A, 4 not passed yet.", bar.Find(".strip").GetAttribute("aria-label"));
        Assert.Equal("4\u00a0left", bar.Find(".end").TextContent);
        Assert.Null(bar.Find(".piu-folderbar").GetAttribute("data-lamp"));
    }

    [Fact]
    public void TheLastChartIsCountedAsOne()
    {
        var bar = Draw(4, [(PhoenixLetterGrade.SSS, 3)]);

        Assert.Equal("1\u00a0left", bar.Find(".end").TextContent);
        Mock.Get(Services.GetRequiredService<IStringLocalizer<App>>()).Verify(words => words["Folder: 1\u00a0left"]);
    }

    [Fact]
    [Trait("Verifies", "FOLDER-006")]
    public void AFolderWithNothingLeftIsLitInTheColorOfItsLowestGrade()
    {
        var bar = Draw(4, [(PhoenixLetterGrade.SSSPlus, 2), (PhoenixLetterGrade.AA, 2)]);

        Assert.Equal((true, "--lamp:var(--grade-aa)"), (bar.Find(".piu-folderbar").HasAttribute("data-lamp"), bar.Find(".piu-folderbar").GetAttribute("style")));
        Assert.Empty(bar.FindAll(".rest"));
        Assert.EndsWith("letters/aa.png", bar.Find(".end > img").GetAttribute("src"));
        Assert.EndsWith("Lamp earned: every chart at AA or better.", bar.Find(".strip").GetAttribute("aria-label"));
    }

    [Theory]
    [Trait("Verifies", "FOLDER-003")]
    [Trait("Verifies", "FOLDER-004")]
    [InlineData(10, 1, "10%", null)]
    [InlineData(10, 4, "40%", 4)]
    [InlineData(10, 3, "30%", 2)]
    [InlineData(10, 5, "50%", 4)]
    [InlineData(11, 5, "45%", 5)]
    [InlineData(97, 96, "98%", 78)]
    public void ItsLevelIsThePassedShareAndTheGradeHeldAcrossTheHighestMark(int size, int passed, string share, int? heldAt)
    {
        var grades = Enumerable.Range(1, passed).Select(at => at == heldAt ? PhoenixLetterGrade.S : at < heldAt ? PhoenixLetterGrade.SSS : PhoenixLetterGrade.A).GroupBy(grade => grade).Select(group => (group.Key, group.Count())).ToArray();
        var bar = Draw(size, grades, p => p.Add(b => b.ShowLevel, true));

        Assert.Equal((share, heldAt == null ? null : "S"), (bar.Find(".held > b").TextContent, bar.FindAll(".held > [data-instead]").SingleOrDefault()?.TextContent));
    }

    [Theory]
    [Trait("Verifies", "FOLDER-003")]
    [Trait("Verifies", "FOLDER-004")]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(11)]
    [InlineData(37)]
    [InlineData(96)]
    public void ItsLevelIsTheOneTheSiteWorksOutForTheSameFolder(int size)
    {
        var charts = Enumerable.Range(0, size).Select(_ => SampleCharts.Odin with { Id = Guid.NewGuid() }).ToArray();
        for (var passed = 0; passed <= size; passed++)
        {
            var scores = charts.Take(passed).Select((chart, at) => (chart.Id, Score: 1_000_000 - at * 5_000)).ToDictionary(play => play.Id, play => play.Score);
            var level = FolderLevelRecord.For(MixEnum.Phoenix2, ChartType.Double, DifficultyLevel.From(23), charts, scores);
            var bar = Draw(size, scores.Values.GroupBy(score => PhoenixScore.From(score).LetterGradeFor(MixEnum.Phoenix2)).Select(grade => (grade.Key, grade.Count())).ToArray(), p => p.Add(b => b.ShowLevel, true));

            Assert.Equal((level.IsLamped ? "Folder Lamp" : $"{level.CompletionPercent}%", level.Grade?.GetName()), (bar.Find(".held > b").TextContent, bar.FindAll(".held > [data-instead]").SingleOrDefault()?.TextContent));
        }
    }

    [Fact]
    [Trait("Verifies", "FOLDER-006")]
    public void TheMarksItClimbsByAreAtTwentyFortySixtyAndEighty()
    {
        var bar = Draw(10, [(PhoenixLetterGrade.S, 5)], p => p.Add(b => b.ShowLevel, true));

        Assert.Equal(["--at:20%", "--at:40%", "--at:60%", "--at:80%"], bar.FindAll(".marks > i").Select(mark => mark.GetAttribute("style")));
        Assert.Equal((1, "--at:40%"), (bar.FindAll(".marks > [data-held]").Count, bar.Find(".marks > [data-now]").GetAttribute("style")));
        Assert.Equal("10 charts. 5 S, 5 not passed yet. 50% passed, S or better across 40%.", bar.Find(".strip").GetAttribute("aria-label"));
        Assert.Equal("Folder Lamp", Draw(2, [(PhoenixLetterGrade.S, 2)], p => p.Add(b => b.ShowLevel, true)).Find(".held > b").TextContent);
    }

    [Fact]
    public void TheLargestSaysHowManyAndPlatesHaveNoLevel()
    {
        var plates = RenderComponent<FolderBar>(p => p.Add(b => b.PlateCounts, new Dictionary<PhoenixPlate, int> { [PhoenixPlate.RoughGame] = 8, [PhoenixPlate.SuperbGame] = 1 }).Add(b => b.Total, 12)
            .Add(b => b.Mix, MixEnum.Phoenix2).Add(b => b.Size, Size.Large).Add(b => b.ShowLevel, true));

        Assert.Equal(["1", "8", "3 not passed"], plates.FindAll(".key > li").Select(part => part.TextContent.Replace("SG", "").Replace("RG", "")));
        Assert.Equal("--n:1;--c:var(--plate-sg)", plates.Find(".strip > i").GetAttribute("style"));
        Assert.Empty(plates.FindAll(".held, .marks, .end"));
    }

    [Fact]
    public void AGradeTheMixDoesNotHaveIsNotDrawnAndRiseHasItsOwn()
    {
        var bar = Draw(5, [(PhoenixLetterGrade.SSS, 1), (PhoenixLetterGrade.AA, 4)], mix: MixEnum.Rise);

        Assert.EndsWith("letters/Rise/aa.png", bar.Find(".end > img").GetAttribute("src"));
        Assert.Equal("5 charts. 1 SSS, 4 not passed yet.", Draw(5, [(PhoenixLetterGrade.SSS, 1), (PhoenixLetterGrade.AAA, 4)], mix: MixEnum.Rise).Find(".strip").GetAttribute("aria-label"));
    }

    [Fact]
    public void TheWholeRowIsItsLinkAndAFolderWithoutChartsIsNothing()
    {
        var bar = Draw(6, [], p => p.Add(b => b.Href, "/TierLists/S26").Add(b => b.Lead, "<b>S26</b>"));

        Assert.Equal(("/TierLists/S26", "S26"), (bar.Find("a.piu-folderbar").GetAttribute("href"), bar.Find(".lead").TextContent));
        Assert.Equal("6 charts. 6 not passed yet.", bar.Find(".strip").GetAttribute("aria-label"));
        Assert.Equal("", Draw(0, []).Markup.Trim());
    }

    private IRenderedComponent<FolderBar> Draw(int total, (PhoenixLetterGrade Grade, int Count)[] grades, Action<ComponentParameterCollectionBuilder<FolderBar>>? more = null,
        MixEnum mix = MixEnum.Phoenix2) => RenderComponent<FolderBar>(p =>
    {
        p.Add(b => b.GradeCounts, grades.ToDictionary(part => part.Grade, part => part.Count)).Add(b => b.Total, total).Add(b => b.Mix, mix);
        more?.Invoke(p);
    });
}
