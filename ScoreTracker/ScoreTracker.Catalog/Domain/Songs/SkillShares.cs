using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Songs;

internal sealed record SkillShares(IReadOnlyDictionary<string, int> ChartsWith, int Charts)
{
    private const int FewestCharts = 10;
    private const int FewestWithIt = 5;
    private const double TooRareToCompare = .03;
    private const int MostAbove = 4;
    private const int MostBelow = 3;

    public static SkillShares Of(IEnumerable<IReadOnlyList<string>> skillsOfEachChart)
    {
        var known = skillsOfEachChart.Where(skills => skills.Count > 0).ToArray();
        return new SkillShares(known.SelectMany(skills => skills.Distinct()).GroupBy(skill => skill).ToDictionary(skill => skill.Key, skill => skill.Count()), known.Length);
    }

    public IReadOnlyList<SkillOfAnArtist> Beside(SkillShares everybodys)
    {
        if (Charts < FewestCharts) return [];
        var skills = everybodys.ChartsWith.Keys.Order(StringComparer.Ordinal).Select(skill => (Charts: ChartsWith.GetValueOrDefault(skill),
                Skill: new SkillOfAnArtist(new ChartBadge(skill, BadgeLabels.DisplayName(skill), BadgeLabels.CategoryFor(skill)), ShareOf(skill), everybodys.ShareOf(skill))))
            .Where(each => each.Skill.Everybodys > TooRareToCompare).ToArray();
        var above = skills.Where(each => each.Charts >= FewestWithIt && each.Skill.Share > each.Skill.Everybodys).Select(each => each.Skill)
            .OrderByDescending(TimesTheUsual).Take(MostAbove);
        var below = skills.Select(each => each.Skill).Where(skill => skill.IsLess).OrderBy(TimesTheUsual).Take(MostBelow).Reverse();
        return [..above, ..below];

        static double TimesTheUsual(SkillOfAnArtist skill)
        {
            return skill.Share / skill.Everybodys;
        }
    }

    private double ShareOf(string skill)
    {
        return (double)ChartsWith.GetValueOrDefault(skill) / Charts;
    }
}
