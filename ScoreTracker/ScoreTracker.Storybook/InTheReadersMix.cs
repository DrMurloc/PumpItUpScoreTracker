using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public abstract class InTheReadersMix : ComponentBase
{
    private static readonly string[] ExplainedWithAPicture = [nameof(HelpText.Pumbility), nameof(HelpText.CompetitiveLevel), nameof(HelpText.ProjectedScore), nameof(HelpText.Plates)];
    private static readonly string[] HandsItOn = ["Mix=\"Mix\"", ", Mix)", "SampleSearch.Charts(Mix)", "Mine(", "WithoutItsBorder(", "<MixPicker ", .. ExplainedWithAPicture.Select(name => $"=\"HelpText.{name}\"")];

    [CascadingParameter]
    protected MixEnum Mix { get; set; } = MixEnum.Phoenix2;

    public static bool Uses(Type example) => example.IsAssignableTo(typeof(InTheReadersMix)) && HandsItOn.Any(code => ExampleFile.TextOf(example).Contains(code, StringComparison.Ordinal));
}
