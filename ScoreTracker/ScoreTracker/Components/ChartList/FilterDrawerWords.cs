using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.MixesLookedAt;
using ScoreTracker.Web.Components.Pql;

namespace ScoreTracker.Web.Components.ChartList;

public sealed class FilterDrawerWords(IStringLocalizer<App> L, IReadOnlyList<MixEnum> mixes)
{
    private readonly PqlConditionWords _conditions = new(L, everyMix: true, mixes.Count > 1);

    private string TheMix => MixesInWords.Of(mixes, L);

    private bool AreSeveral => mixes.Count > 1;

    public string NobodyRatedThem => AreSeveral ? L["Nobody has rated the charts of these mixes."] : L["Nobody has rated the charts of {0}.", TheMix];

    public string EverythingByThen => L["For a machine that’s behind: everything {0} had by then.", TheMix];

    public string Of(PqlHelpCondition condition)
    {
        return _conditions.InShort(condition.Means);
    }

    public string Of(FilterPart part)
    {
        return part switch
        {
            FilterPart.Level => L["Level"],
            FilterPart.Type => L["Type"],
            FilterPart.YourScores => AreSeveral ? L["Your scores on the mix it shows"] : L["Your scores on {0}", TheMix],
            FilterPart.Skills => L["Skills"],
            FilterPart.SongArtist => L["Charts: Song Artist"],
            FilterPart.StepArtist => L["Step Artist"],
            FilterPart.SongType => L["PQL: Song type"],
            FilterPart.Channel => L["Channel"],
            FilterPart.OtherMixes => L["Your scores on other mixes"],
            FilterPart.GradePlateAndLists => L["Grade, plate and lists"],
            FilterPart.HowHard => L["How hard it is"],
            FilterPart.SpeedAndLength => L["Speed and length"],
            _ => L["Through the mixes"]
        };
    }

    public string Of(FilterKind kind)
    {
        return kind switch
        {
            FilterKind.OldLevel => L["Before Exceed"],
            FilterKind.Grade => L["Your grade, or better"],
            FilterKind.Score => L["PQL: Your score"],
            FilterKind.Plate => L["Your plate"],
            FilterKind.SavedIn => L["Your lists"],
            FilterKind.RecordedDays => L["When you set it"],
            FilterKind.PassDifficulty => L["To pass, for its level"],
            FilterKind.ScoreDifficulty => L["To score, for its level"],
            FilterKind.ScoringLevel => L["Scoring level"],
            FilterKind.Nps => L["PQL: Notes per second"],
            FilterKind.NoteCount => L["Charts: Notes"],
            FilterKind.Bpm => L["BPM"],
            FilterKind.BpmChanges => L["Its speed"],
            FilterKind.Duration => L["Length"],
            FilterKind.Debut => AreSeveral ? L["What its last mix here did to it"] : L["What {0} did to it", TheMix],
            FilterKind.Version => L["Added to {0} in", TheMix],
            FilterKind.DebutMix => L["First came out on"],
            _ => L["Was it on this mix?"]
        };
    }

    public string Of(FilterKind kind, FilterChoice choice)
    {
        if (kind == FilterKind.EverLevel) return choice.IsOn ? L["At any time in its life"] : L["Add the ones that were {0} once", _conditions.InShort(choice.Means)];
        if (choice.Means is not PqlAsks { Values: [var value] } asks) return L["Broken"];
        return kind switch
        {
            FilterKind.YourScores => _conditions.InShort(asks),
            FilterKind.OldLevel when LegacySlotHelperMethods.TryParseLegacySlot(value.First!.Text, out var name) => name.GetName(),
            FilterKind.PassedOn when value.First == null => asks.Sign == "=" ? L["Passed nowhere"] : L["Passed anywhere"],
            FilterKind.PassedOn => _conditions.InShort(asks),
            FilterKind.CountsIn => L["In your top 50"],
            FilterKind.RecordedDays => value.First!.Number switch
            {
                7 => L["Charts: This week"],
                30 => L["Last 30 days"],
                90 => L["Last 90 days"],
                _ => L["Over a year ago"]
            },
            FilterKind.BpmChanges => value.First!.Text == "true" ? L["Changes on the way"] : L["Stays the same"],
            FilterKind.Debut => L["Charts: New"],
            FilterKind.Change => value.First!.Text switch
            {
                "Uprated" => L["Uprated"],
                "Downrated" => L["Downrated"],
                _ => L["Charts: Back"]
            },
            FilterKind.Version or FilterKind.UpToVersion => Update(value.First!.Text),
            FilterKind.Type when value.First!.Text == "Co-op" => L["LevelMap: Co-op"],
            FilterKind.Type or FilterKind.Skill or FilterKind.SongType or FilterKind.PassDifficulty or FilterKind.ScoreDifficulty or FilterKind.SavedIn =>
                L[value.First!.Text],
            FilterKind.OnMix when asks.Sign == "<>" => L["Charts: Not {0}", value.First!.Text],
            FilterKind.Score or FilterKind.ScoringLevel or FilterKind.Nps or FilterKind.NoteCount or FilterKind.Bpm or FilterKind.Duration =>
                asks.Sign switch
                {
                    "<=" => L["Charts: Up to {0}", End(value.First!)],
                    ">=" => L["{0} and up", End(value.First!)],
                    _ => L["{0} to {1}", End(value.First!), End(value.Last!)]
                },
            _ => value.First!.Text
        };
    }

    private static string Update(string version)
    {
        return char.IsAsciiDigit(version[0]) ? $"v{version}" : version;
    }

    private static string End(PqlAskedEnd end)
    {
        return end.Number?.ToString("#,0.##") ?? end.Text;
    }
}
