using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Web.Services;

public static class StepChartStrings
{
    public static MarkupString For<T>(IStringLocalizer<T> localizer)
    {
        return new MarkupString(JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["spike"] = localizer["Difficulty Spike: {0}"],
            ["veryFast"] = localizer["Very Fast"],
            ["fast"] = localizer["Fast"],
            ["slow"] = localizer["Slow"],
            ["verySlow"] = localizer["Very Slow"],
            ["upper"] = localizer["Upper"],
            ["lower"] = localizer["Lower"],
            ["center"] = localizer["Center"],
            ["lifeBreak"] = localizer["Life Bar Break"],
            ["passG"] = localizer["Pass G"],
            ["walkOff"] = localizer["Walk off"],
            ["unknownBreak"] = localizer["Unknown Break"],
            ["stagePass"] = localizer["Stage Pass"],
            ["yourRuns"] = localizer["Your runs"],
            ["scrollSpeed"] = localizer["Scroll speed"],
            ["finishedOne"] = localizer["1 broken run made it to the end"],
            ["finishedMany"] = localizer["{0} broken runs made it to the end"],
            ["leftFoot"] = localizer["Left foot"],
            ["rightFoot"] = localizer["Right foot"]
        }));
    }
}
