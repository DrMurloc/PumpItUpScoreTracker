using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class FolderPickerTests : ComponentTestBase
{
    private static readonly Folder S21 = new(ChartType.Single, 21);

    [Theory]
    [InlineData(ChartType.Single, 21, "S21", "Previous: S20", "Next: S22")]
    [InlineData(ChartType.Single, 1, "S1", "Previous", "Next: S2")]
    [InlineData(ChartType.Single, 26, "S26", "Previous: S25", "Next")]
    [InlineData(ChartType.CoOp, 3, "Co-op ×3", "Previous: Co-op ×2", "Next: Co-op ×4")]
    public void TheRowSaysWhereYouAreAndWhereAStepGoes(ChartType type, int level, string name, string back, string on)
    {
        var picker = Picker(new Folder(type, level));

        Assert.Equal((name, $"Folder: {name}"), (picker.Find(".now > .what > b").TextContent, picker.Find(".now > .piu-hide").TextContent + picker.Find(".now > .what > b").TextContent));
        Assert.Equal([back, on], picker.FindAll(".step").Select(step => step.GetAttribute("aria-label")));
        Assert.Equal([!back.Contains(':'), !on.Contains(':')], picker.FindAll(".step").Select(step => step.GetAttribute("aria-disabled") == "true"));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "Singles 26|Doubles 29|Co-op 4")]
    [InlineData(MixEnum.Rise, "Singles 26|Half-Doubles 29")]
    public void TheMixSaysWhichTypesThereAre(MixEnum mix, string types)
    {
        var picker = Picker(S21, mix);

        Assert.Equal(types.Split('|'), picker.FindAll(".levels").Select(levels => $"{levels.GetAttribute("aria-label")} {levels.Children.Length}"));
        Assert.Equal(types.Split('|').Select(type => type[..type.LastIndexOf(' ')]), picker.FindAll(".types span").Select(type => type.TextContent));
    }

    [Fact]
    public void WhatIsEmptyIsGreyTheStepsGoOverItAndATypeWithOnlyGreyOnesIsGreyToo()
    {
        var picker = RenderComponent<FolderPicker>(p => p.Add(f => f.Mix, MixEnum.Phoenix2).Add(f => f.Value, new Folder(ChartType.Single, 22)).Add(f => f.WhyOff, "Nobody has these.")
            .Add(f => f.IsOff, folder => folder is { Type: ChartType.Single, Level: 23 or 24 } or { Type: ChartType.Double } or { Type: ChartType.CoOp }));

        Assert.Equal("Next: S25", picker.FindAll(".step")[1].GetAttribute("aria-label"));
        Assert.Equal(["s23", "s24"], picker.FindAll("[data-type=s] > :disabled").Select(level => level.GetAttribute("data-folder")));
        Assert.Equal(["Singles", "Doubles"], picker.FindAll(".types span").Select(type => type.TextContent));
        Assert.Equal([false, true], picker.FindAll(".types input").Select(type => type.HasAttribute("disabled")));
        Assert.Equal("Nobody has these.", picker.Find($"#{picker.Find("[data-type=s]").GetAttribute("aria-describedby")}").TextContent);
    }

    [Fact]
    [Trait("Verifies", "LIB-017")]
    public void WithAddressesTheStepsAndEveryLevelAreLinksAndWhatIsEmptyLeadsNowhere()
    {
        var picker = RenderComponent<FolderPicker>(p => p.Add(f => f.Mix, MixEnum.Phoenix2).Add(f => f.Value, new Folder(ChartType.Single, 22)).Add(f => f.AllowAll, true)
            .Add(f => f.IsOff, folder => folder is { Type: ChartType.Single, Level: 23 }).Add(f => f.FolderHref, folder => folder.Level == null ? "/TierLists" : $"/TierLists/{folder}"));

        Assert.Equal(["/TierLists/S21", "/TierLists/S24"], picker.FindAll("a.step").Select(step => step.GetAttribute("href")));
        Assert.Equal([null, "/TierLists/S24"], picker.FindAll("[data-type=s] > a.lv").Skip(22).Take(2).Select(level => level.GetAttribute("href")));
        Assert.Equal(("link", "true"), (picker.Find("[data-folder=s23]").GetAttribute("role"), picker.Find("[data-folder=s23]").GetAttribute("aria-disabled")));
        Assert.Equal(("/TierLists", "s22"), (picker.Find("a.every").GetAttribute("href"), picker.Find("a[aria-current]").GetAttribute("data-folder")));
        Assert.Empty(picker.FindAll("button.step, button.lv"));
    }

    [Fact]
    public void ThePanelStopsOnceForTheTabKeyAtYourFolder()
    {
        var picker = Picker(S21);

        Assert.Equal("s21", picker.Find("[data-type=s] > :not([tabindex])").GetAttribute("data-folder"));
        Assert.Equal(["s21", "d1", "coop2"], picker.FindAll(".levels > :not([tabindex])").Select(level => level.GetAttribute("data-folder")));
        Assert.Equal("s21", picker.Find("[aria-current=true]").GetAttribute("data-folder"));
        Assert.Equal("s", picker.Find(".types input[checked]").GetAttribute("value"));
    }

    [Fact]
    public async Task WhatTheScriptPickedIsHeardOnceAndAnsweredSoItCanFollowThePage()
    {
        var heard = new List<Folder>();
        var picker = RenderComponent<FolderPicker>(p => p.Add(f => f.Mix, MixEnum.Phoenix2).Add(f => f.Value, S21).Add(f => f.AllowAll, true).Add(f => f.ValueChanged, EventCallback.Factory.Create<Folder>(this, heard.Add)));

        await PickAsync("d23", 1);
        await PickAsync("all", 2);
        await PickAsync("s21", 3);

        Assert.Equal([new Folder(ChartType.Double, 23), Folder.All], heard);
        Assert.Equal("3", picker.Find(".piu-folderpicker").GetAttribute("data-heard"));

        Task PickAsync(string folder, int number) => picker.Find(".piu-folderpicker").TriggerEventAsync("onfolderpicked", new FolderPickedEventArgs { Folder = folder, Number = number });
    }

    [Fact]
    public async Task SeveralAreTickedAndTakenOutAndEachHasARowInOrder()
    {
        IReadOnlyList<Folder> folders = [new(ChartType.Double, 22), new(ChartType.Single, 21)];
        var picker = RenderComponent<FolderPicker>(p => p.Add(f => f.Mix, MixEnum.Phoenix2).Add(f => f.Values, folders).Add(f => f.ValuesChanged, EventCallback.Factory.Create<IReadOnlyList<Folder>>(this, all => folders = all))
            .Add(f => f.End, folder => $"<i>{folder}</i>"));
        Assert.Equal(["S21", "D22"], picker.FindAll(".rows .title").Select(row => row.TextContent.Trim()));
        Assert.Equal(["S21", "D22"], picker.FindAll(".rows i").Select(end => end.TextContent));

        await picker.Find("[data-folder=s20]").ClickAsync(new MouseEventArgs());
        Assert.Equal([new(ChartType.Double, 22), new(ChartType.Single, 21), new Folder(ChartType.Single, 20)], folders);

        await picker.FindAll(".rows .piu-iconbtn")[0].ClickAsync(new MouseEventArgs());
        Assert.Equal([new Folder(ChartType.Double, 22)], folders);

        picker.SetParametersAndRender(p => p.Add(f => f.Values, folders).Add(f => f.IsOff, folder => !folders.Contains(folder)));
        Assert.Equal(["Singles", "Doubles1", "Co-op"], picker.FindAll(".types > label").Select(type => type.TextContent));

        picker.SetParametersAndRender(p => p.Add(f => f.Values, []));
        Assert.Equal("Nothing picked yet.", picker.Find(".none").TextContent);
        Assert.Empty(picker.FindAll(".in > .now, [popover]"));
    }

    [Fact]
    public void HowMuchYouHavePassedIsALineUnderTheLevelAndInItsName()
    {
        var picker = RenderComponent<FolderPicker>(p => p.Add(f => f.Mix, MixEnum.Phoenix2).Add(f => f.Value, S21).Add(f => f.ProgressOf, folder => folder == S21 ? .8999 : 0));

        Assert.Equal(("Single 21, 89% passed", "--p:0.9"), (picker.Find("[data-folder=s21]").GetAttribute("aria-label"), picker.Find("[data-folder=s21] > i").GetAttribute("style")));
        Assert.StartsWith("The line is how much you’ve passed.", picker.Find(".says").TextContent);
    }

    [Fact]
    public void WhileTheListChangesItsNameCanStillBeRead()
    {
        var picker = RenderComponent<FolderPicker>(p => p.Add(f => f.Mix, MixEnum.Phoenix2).Add(f => f.Value, S21).Add(f => f.Disabled, true));

        Assert.Equal((null, "true"), (picker.Find(".now").GetAttribute("popovertarget"), picker.Find(".now").GetAttribute("aria-disabled")));
        Assert.All(picker.FindAll(".step"), step => Assert.Equal("true", step.GetAttribute("aria-disabled")));
    }

    private IRenderedComponent<FolderPicker> Picker(Folder folder, MixEnum mix = MixEnum.Phoenix2) => RenderComponent<FolderPicker>(p => p.Add(f => f.Mix, mix).Add(f => f.Value, folder));
}
