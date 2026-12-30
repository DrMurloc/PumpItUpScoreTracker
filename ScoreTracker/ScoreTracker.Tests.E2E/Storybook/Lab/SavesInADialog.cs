using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Sections;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class SavesInADialog : LabPart
{
    private string? _error;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Drawn);
        builder.AddContent(1, Draw.Part<Button>(("id", "open-chart"), ("Opens", "chart"), ("ChildContent", Draw.Words("Caprice of DJ Otada"))));
        builder.AddContent(2, Draw.Part<Dialog>(("Id", "chart"), ("Title", "Caprice of DJ Otada"), ("Closes", CloseRule.AskFirst), ("Foot", Draw.Part<SectionOutlet>(("SectionName", "save"))),
            ("ChildContent", Draw.Part<ScoreInPlace>(("id", "form"), ("Chart", SampleCharts.CapriceOfDjOtada), ("Mix", MixEnum.Phoenix2), ("Before", SampleRecords.Mine), ("Starts", SampleRecords.Mine), ("SavesIn", "save"), ("data-focus", ""), ("Error", _error), ("OnSave", EventCallback.Factory.Create<ScoreEntry>(this, FailAsync))))));
    }

    private async Task FailAsync(ScoreEntry score)
    {
        _error = null;
        await AnswerAsync();
        _error = "It didn’t save.";
    }
}
