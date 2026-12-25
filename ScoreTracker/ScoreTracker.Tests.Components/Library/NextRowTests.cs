using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class NextRowTests : ComponentTestBase
{
    private static readonly Regex EachDrawingsOwn = new("(?<=\")(pop|help)-[0-9a-f]+(?=\")|(?<= blazor:on[a-z]+=\")[0-9]+(?=\")", RegexOptions.None, TimeSpan.FromSeconds(1));

    private static readonly PlayMark InTheTop50 = new(PlayMarkKind.Top50, "6th", "In your PUMBILITY top 50");

    private static readonly IReadOnlyDictionary<Type, (string Setting, object? One, object? Next)[]> Parts = new Dictionary<Type, (string Setting, object? One, object? Next)[]>
    {
        [typeof(DifficultyBubble)] = [("Chart", SampleCharts.Odin, SampleCharts.Cleaner), ("Mix", MixEnum.Phoenix2, MixEnum.XX), ("Glow", BubbleGlow.Held, BubbleGlow.None), ("Href", "#", null)],
        [typeof(Jacket)] = [("Song", SampleCharts.Odin.Song, SampleCharts.Cleaner.Song), ("Fade", false, true), ("Grey", true, false)],
        [typeof(ChartName)] = [("Chart", SampleCharts.Odin, SampleCharts.LongestName), ("Mix", MixEnum.Phoenix2, MixEnum.Phoenix), ("Note", "Gram", null), ("ShowPicture", true, false)],
        [typeof(SkillTag)] = [("Name", "Twists", "Drills"), ("Category", SkillKind.Twists, SkillKind.StaminaAndRuns), ("Amount", "22%", null), ("Core", true, false)],
        [typeof(GameArt)] = [("Art", ArtKind.Grade, ArtKind.Plate), ("Name", "SSS+", "Perfect Game"), ("Mix", MixEnum.Phoenix2, MixEnum.XX), ("Off", false, true)],
        [typeof(Score)] = [("Value", new ScoreEntry(986_593, PhoenixPlate.MarvelousGame), new ScoreEntry(897_482, ScoreResult.Broken)), ("Mix", MixEnum.Phoenix2, MixEnum.Rise)],
        [typeof(Judgements)] = [("Counts", new JudgementCounts(886, 13, 2, 1, 2, 781), new JudgementCounts(1159, 0, 0, 0, 0)), ("Size", Size.Medium, Size.Small)],
        [typeof(PlayMarks)] = [("Items", new[] { new(PlayMarkKind.Gain, "+7.6", "What this play added to your PUMBILITY"), InTheTop50, new(PlayMarkKind.Tries, "12 tries", "Attempts before this clear") }, new[] { InTheTop50 })],
        [typeof(Change)] = [("By", 55d, -3.24), ("Of", ChangeKind.Places, ChangeKind.Amount), ("Since", "last week", null)],
        [typeof(ValueTag)] = [("Value", "364.07", "+4.9"), ("Unit", "pts", null), ("Hollow", true, false)],
        [typeof(PlayerName)] = [("Player", SamplePlayers.Twistr, SamplePlayers.Kaiju7), ("Mark", PlayerMark.Rival, PlayerMark.None), ("Note", "Pass Pusher", null)],
        [typeof(PlayerFace)] = [("Player", SamplePlayers.Twistr, SamplePlayers.Padawan)],
        [typeof(Monogram)] = [("Name", "Bay Area Pump", "Set Planner"), ("Picture", null, SamplePictures.OfATool)],
        [typeof(PlaystyleTag)] = [("Playstyle", RecapPlayerType.PassPusher, RecapPlayerType.Perfectionist), ("Short", false, true)],
        [typeof(TitleBadge)] = [("Name", "DIAMOND LV.4", "[S] EXPERT LV.4"), ("Mix", MixEnum.Phoenix2, MixEnum.Phoenix), ("ShowName", false, true)],
        [typeof(ProgressBar)] = [("Value", 737.55, 12d), ("Max", 1000d, 214d), ("Gained", 36.35, 0d), ("Label", "DIAMOND to RED BERYL", "Drills"), ("Words", null, "12 of 214")],
        [typeof(FolderBar)] = [("GradeCounts", Grades((PhoenixLetterGrade.SSS, 3), (PhoenixLetterGrade.A, 5)), Grades((PhoenixLetterGrade.AA, 4))), ("Total", 84, 4), ("Mix", MixEnum.Phoenix2, MixEnum.Phoenix)]
    };

    public static TheoryData<string> Names() => new(Parts.Keys.Select(part => part.Name));

    [Theory]
    [MemberData(nameof(Names))]
    public void TheNextOneUnderTheSameTagLooksAsIfItHadBeenDrawnFirst(string name)
    {
        var part = Parts.Keys.Single(each => each.Name == name);
        var place = Draw(part, isNext: false);
        var one = Drawn(place);

        place.SetParametersAndRender(p => p.Add(d => d.Parameters, Settings(part, isNext: true)));

        Assert.Equal(Drawn(Draw(part, isNext: true)), Drawn(place));
        Assert.NotEqual(one, Drawn(place));
    }

    private IRenderedComponent<DynamicComponent> Draw(Type part, bool isNext) =>
        RenderComponent<DynamicComponent>(p => p.Add(d => d.Type, part).Add(d => d.Parameters, Settings(part, isNext)));

    private static Dictionary<string, object> Settings(Type part, bool isNext) => Parts[part].ToDictionary(set => set.Setting, set => (isNext ? set.Next : set.One)!);

    private static string Drawn(IRenderedFragment place) => EachDrawingsOwn.Replace(place.Markup, "");

    private static Dictionary<PhoenixLetterGrade, int> Grades(params (PhoenixLetterGrade Grade, int Charts)[] counts) => counts.ToDictionary(count => count.Grade, count => count.Charts);
}
