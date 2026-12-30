using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.ChartDetails;

public sealed record ShownGrades(IReadOnlyList<GraphBar> Bars, PhoenixLetterGrade Grade, int HaveIt, int Passes, bool IsYours)
{
    private const int FewestPasses = 5;
    private const string NotYours = "graph-quiet";

    public static ShownGrades? Of(MixEnum mix, IReadOnlyDictionary<PhoenixLetterGrade, int> passes, PhoenixLetterGrade? yours)
    {
        if (passes.Values.Sum() < FewestPasses) return null;

        var ladder = PhoenixLetterGradeHelperMethods.LadderFor(mix).Reverse()
            .Select(grade => (Grade: grade, Passes: Math.Max(passes.GetValueOrDefault(grade), grade == yours ? 1 : 0))).ToArray();
        var all = ladder.Sum(step => step.Passes);
        var first = Array.FindIndex(ladder, step => step.Passes > 0);
        var last = Array.FindLastIndex(ladder, step => step.Passes > 0);
        var said = yours ?? ladder.First(step => HaveOrBetter(step.Grade) * 2 >= all).Grade;

        return new ShownGrades(ladder[Math.Max(0, first - 1)..(last + 1)].Select(BarOf).ToArray(), said, HaveOrBetter(said), all, yours != null);

        int HaveOrBetter(PhoenixLetterGrade grade) => ladder.Where(step => step.Grade >= grade).Sum(step => step.Passes);

        GraphBar BarOf((PhoenixLetterGrade Grade, int Passes) step) => new(step.Grade.GetName(), step.Passes, step.Grade == yours ? $"grade-{step.Grade.ToString().ToLowerInvariant()}" : NotYours);
    }
}
