using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Folders : LabPart
{
    private readonly List<string> _heard = [];

    private Folder _folder = new(ChartType.Single, 19);
    private bool _isStubborn;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:2rem;overflow:hidden", Draw.All(Drawn, Draw.Html(" "), Draw.Box("b id=heard", Draw.Words(string.Join(" ", _heard))))));
        builder.AddContent(1, Draw.Part<Button>(("id", "stubborn"), ("ChildContent", Draw.Words("Stay where you are")), ("OnClick", EventCallback.Factory.Create(this, () => _isStubborn = true))));
        builder.AddContent(2, Draw.Part<Button>(("id", "elsewhere"), ("ChildContent", Draw.Words("Go to D23")), ("OnClick", EventCallback.Factory.Create(this, () => _folder = new Folder(ChartType.Double, 23)))));
        builder.AddContent(3, Draw.Box("div id=folders style=max-width:24rem", Draw.All(
            Draw.Part<FolderPicker>(("Mix", MixEnum.Phoenix2), ("Value", _folder), ("AllowAll", true), ("IsOff", (Folder folder) => folder is { Type: ChartType.Single, Level: 23 or 24 }), ("ValueChanged", EventCallback.Factory.Create<Folder>(this, Go))),
            Draw.Box("div style=height:150rem", Draw.Words("The list")))));
        builder.AddContent(4, Draw.Box("div id=ladder style=max-width:20rem", Draw.Part<TitleLadder>(("Name", "CO-OP"), ("Mix", MixEnum.Phoenix2), ("Steps", SampleTitles.Steps("CO-OP", "1:earned|2:earned|3:42|4|5|6|7|8|9|10|ADVANCED|EXPERT|MASTER")), ("Words", "2 of 13"),
            ("OnPick", EventCallback.Factory.Create<TitleStep>(this, step => _heard.Add(step.Words!))))));
        builder.AddMarkupContent(5, "<button id=\"after\">After</button>");
        builder.AddMarkupContent(8, "<style>#inside>.body{padding-top:0}</style>");
        builder.AddContent(6, Draw.Part<Button>(("id", "open-inside"), ("Opens", "inside"), ("ChildContent", Draw.Words("Open it in a dialog"))));
        builder.AddContent(7, Draw.Part<Dialog>(("Id", "inside"), ("Title", "Pick a folder"), ("ChildContent", Draw.Box("div", Draw.All(
            Draw.Part<FolderPicker>(("Mix", MixEnum.Phoenix2), ("Value", _folder), ("ValueChanged", EventCallback.Factory.Create<Folder>(this, Go))), Draw.Box("div style=height:150rem", Draw.Words("Its charts")))))));
    }

    private void Go(Folder folder)
    {
        _heard.Add($"{folder.Type.GetShortHand()}{folder.Level}");
        if (!_isStubborn) _folder = folder;
    }
}
