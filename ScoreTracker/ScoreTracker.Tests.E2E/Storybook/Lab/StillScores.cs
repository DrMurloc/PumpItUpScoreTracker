using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using ScoreTracker.Storybook.Pages.Scores;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class StillScores : ComponentBase
{
    private static readonly ScoreEntry Passed = new(982_276, PhoenixPlate.TalentedGame);
    private static readonly ScoreEntry Broken = new(945_672, ScoreResult.Broken);

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        foreach (var typed in new[] { "", "9", "98", "986", "986120", "98612", "000", "099", "1000", "10000", "1000000", "1000001", "9999999" })
            foreach (var mix in new[] { MixEnum.Phoenix2, MixEnum.Rise })
                builder.AddContent(0, Draw.Part<HalfTypedScoreField>(("Label", $"{mix} {typed}"), ("Mix", mix), ("Typed", typed)));
        foreach (var number in new[] { 0, 986, 45_000, 499_999, 945_000, 998_000 }) builder.AddContent(1, Draw.Part<ScoreField>(("Label", $"{number}"), ("Mix", MixEnum.Phoenix), ("Value", number)));
        builder.AddContent(2, Draw.Part<ScoreField>(("Label", "Refused"), ("Mix", MixEnum.Phoenix2), ("Value", 986_540), ("Error", "That chart has no such score.")));
        foreach (var before in new[] { null, Passed, Broken })
            foreach (var keep in Enum.GetValues<ScoreKeep>())
                foreach (var typed in new ScoreEntry[] { new(982_276), new(991_000), new(940_000), new(1_000_000), new(991_000, ScoreResult.Broken), new(940_000, ScoreResult.Broken) })
                    builder.AddContent(3, Draw.Part<FilledScoreForm>(("Chart", SampleCharts.Odin), ("Mix", MixEnum.Phoenix2), ("Before", before), ("Keep", keep), ("Typed", typed)));
        foreach (var typed in new ScoreEntry[] { new(940_000, PhoenixPlate.FairGame), new(982_276, PhoenixPlate.SuperbGame), new(986_540, PhoenixPlate.SuperbGame), new(994_900, PhoenixPlate.SuperbGame), new(998_000, PhoenixPlate.SuperbGame), new(1_000_000), Broken })
            foreach (var costs in new double?[] { null, SampleRecords.AGreatCosts })
                builder.AddContent(5, Draw.Part<ScoreInPlace>(("Chart", SampleCharts.Odin), ("Mix", MixEnum.Phoenix2), ("Before", Passed), ("Starts", typed), ("GreatCosts", costs)));
        foreach (var typed in new ScoreEntry[] { new(XXLetterGrade.S), new(XXLetterGrade.S, 12_000_000), new(XXLetterGrade.S, 12_640_500), new(XXLetterGrade.S, 13_000_000), new(XXLetterGrade.F, isBroken: true), new(XXLetterGrade.F, 12_000_000, true) })
            builder.AddContent(6, Draw.Part<ScoreInPlace>(("Chart", SampleCharts.Odin), ("Mix", MixEnum.XX), ("Before", SampleRecords.MyLetter), ("Starts", typed)));
        builder.AddContent(4, Draw.Part<FilledScoreForm>(("Chart", SampleCharts.Odin), ("Mix", MixEnum.Phoenix2), ("Before", Passed), ("Keep", ScoreKeep.Higher), ("KeepsThePass", true), ("Typed", new ScoreEntry(991_000, ScoreResult.Broken))));
    }
}
