using ScoreTracker.Components.Theming;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services.Theming;

namespace ScoreTracker.Web.Services;

public enum RungState
{
    Locked,

    Active,

    Earned
}

public enum TitleSection
{
    Progression,
    Skill,
    CoOp,
    Plates,
    BossBreakers,
    StepArtists,
    PlayCount,
    OneOffs
}

public sealed record TitleRung(
    TitleProgress Progress,
    RungState State,
    bool Official,
    double Fraction,
    double Share,
    RarityBand Band)
{
    public Title Title => Progress.Title;
    public int Rung => Progress.Title.Rung;
}

public sealed record TitleRailRow(Name Name, IReadOnlyList<TitleRung> Rungs)
{
    public int Earned => Rungs.Count(r => r.State == RungState.Earned);
    public int Total => Rungs.Count;

    public TitleRung? Active => Rungs.FirstOrDefault(r => r.State == RungState.Active);

    public bool Official => Rungs.All(r => r.Official);
}

public sealed record TitleSectionRows(
    TitleSection Section,
    IReadOnlyList<TitleRailRow> Rails,
    IReadOnlyList<TitleRung> OneOffs)
{
    public int Total => Rails.Sum(r => r.Total) + OneOffs.Count;
    public int Earned => Rails.Sum(r => r.Earned) + OneOffs.Count(o => o.State == RungState.Earned);
}

public static class TitleRails
{
    private static TitleSection SectionFor(Title title)
    {
        if (title is Phoenix2TitleSetTitle) return TitleSection.Skill;

        var category = title.Category.ToString();
        return category switch
        {
            "Difficulty" => TitleSection.Progression,
            "Skill" => TitleSection.Skill,
            "CoOp" or "CO-OP" => TitleSection.CoOp,
            "Plates" => TitleSection.Plates,
            "Boss Breaker" => TitleSection.BossBreakers,
            "Step Artist" => TitleSection.StepArtists,
            "Play Count" => TitleSection.PlayCount,
            _ => title.Ladder != null ? TitleSection.Skill : TitleSection.OneOffs
        };
    }

    public static IReadOnlyList<TitleSectionRows> Build(IEnumerable<TitleProgress> progress, TitleRarityRecord rarity)
    {
        var rungs = progress.Select(p => Rung(p, rarity)).ToArray();

        return Enum.GetValues<TitleSection>()
            .Select(section =>
            {
                var mine = rungs.Where(r => SectionFor(r.Title) == section).ToArray();
                var rails = mine.Where(r => r.Title.Ladder != null)
                    .GroupBy(r => r.Title.Ladder!.Value)
                    .Select(g => new TitleRailRow(g.Key, g.OrderBy(r => r.Rung).ToArray()))
                    .ToArray();
                var oneOffs = mine.Where(r => r.Title.Ladder == null).ToArray();
                return new TitleSectionRows(section, rails, oneOffs);
            })
            .Where(s => s.Total > 0)
            .ToArray();
    }

    public static TitleRung? WornTitle(IEnumerable<TitleSectionRows> sections)
    {
        var progression = sections.FirstOrDefault(s => s.Section == TitleSection.Progression);
        if (progression == null) return null;

        TitleRung? Furthest(IEnumerable<TitleRailRow> rails)
        {
            return rails.SelectMany(r => r.Rungs)
                .Where(r => r.State == RungState.Earned)
                .OrderByDescending(r => r.Title is PhoenixDifficultyTitle d ? (int)d.Level : 0)
                .ThenByDescending(r => r.Title.CompletionRequired)
                .FirstOrDefault();
        }

        var merged = progression.Rails.Where(r => r.Name == MergedPoolRail).ToArray();
        return Furthest(merged) ?? Furthest(progression.Rails.Where(r => r.Name != MergedPoolRail));
    }

    private static readonly Name MergedPoolRail = "[P.B]";

    private static TitleRung Rung(TitleProgress progress, TitleRarityRecord rarity)
    {
        var official = progress.Title.CompletionRequired <= 0;
        var fraction = official ? 0 : progress.PercentComplete;

        var state = progress.IsComplete ? RungState.Earned
            : official || fraction <= 0 ? RungState.Locked
            : RungState.Active;

        var share = rarity.ShareOf(progress.Title.Name);
        return new TitleRung(progress, state, official, fraction, share, ThemeScales.BandFor(1 - share));
    }
}
