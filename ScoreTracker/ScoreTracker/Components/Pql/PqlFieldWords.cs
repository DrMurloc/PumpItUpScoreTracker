using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Web.Components.Pql;

public sealed record PqlFieldWords(string Name, string Holds)
{
    private static readonly string[] All =
    [
        "level", "type", "skill", "noteCount", "nps", "stepArtist", "version", "onMix", "debutMix", "everLevel", "change", "debut", "song", "artist",
        "songType", "channel", "bpm", "slowestBpm", "fastestBpm", "bpmChanges", "duration", "passDifficulty",
        "scoreDifficulty", "scoringLevel", "passed", "played", "grade", "score", "plate", "passedOn", "savedIn", "countsIn", "recordedDays"
    ];

    public string? More { get; init; }

    public string? Less { get; init; }

    public string? Highest { get; init; }

    public string? Lowest { get; init; }

    public bool HoldsSeveral { get; init; }

    public bool HasNamesInOrder { get; init; }

    public bool IsYesOrNo { get; init; }

    public static IReadOnlyList<PqlReadersWord> OfTheReader(IStringLocalizer<App> L, bool everyMix = false)
    {
        return All.Select(field => (Field: field, Words: Of(field, L, everyMix)))
            .Select(field => new PqlReadersWord(field.Field, field.Words.Name, field.Words.Holds)).ToArray();
    }

    public static PqlFieldWords Of(string field, IStringLocalizer<App> L, bool everyMix = false)
    {
        return field switch
        {
            "level" => new PqlFieldWords(L["Level"],
                L["The number on its bubble. S20 is Singles only, 20 is either side"])
            {
                More = L["harder"], Less = L["easier"]
            },
            "type" => new PqlFieldWords(L["Type"], L["Single, Double, Co-op and their kinds"]),
            "skill" => new PqlFieldWords(L["Skill"], L["What the steps ask of you. A chart has up to three"])
            {
                HoldsSeveral = true
            },
            "noteCount" => new PqlFieldWords(L["PQL: Note count"], L["How many notes it has"]),
            "nps" => new PqlFieldWords(L["PQL: Notes per second"], L["How dense it is"])
            {
                More = L["denser"], Less = L["lighter"]
            },
            "stepArtist" => new PqlFieldWords(L["Charts: Step artist"], L["Who made the steps, alone or with others"]),
            "version" => new PqlFieldWords(L["PQL: Added in"], L["The update that brought it to this mix"])
            {
                More = L["PQL: later"], Less = L["PQL: earlier"], Highest = L["PQL: newest"], Lowest = L["PQL: oldest"],
                HasNamesInOrder = true
            },
            "onMix" => OfMixes(L["On mix"],
                L["A mix it has been on, whether or not it’s still there. One that fits is enough"], L),
            "debutMix" => OfMixes(L["Debut mix"], L["The mix it first came out on"], L),
            "everLevel" => new PqlFieldWords(L["Ever at level"], L["Every level it has stood at, on any mix"])
            {
                More = L["harder"], Less = L["easier"]
            },
            "change" => new PqlFieldWords(L["Change"], L["What the mix did to it, against the mix before"])
            {
                HoldsSeveral = true
            },
            "debut" when everyMix => new PqlFieldWords(L["New on this mix"], L["Charts: It came out in this mix"])
            {
                IsYesOrNo = true
            },
            "debut" => new PqlFieldWords(L["New in this mix"], L["It came out in this mix"]) { IsYesOrNo = true },
            "song" => new PqlFieldWords(L["Song"], L["Its name, or a piece of it"]),
            "artist" when everyMix => new PqlFieldWords(L["Charts: Song artist (capital)"],
                L["Who made the song, alone, with others or under another name"]),
            "artist" => new PqlFieldWords(L["Artist"], L["Who made the song"]),
            "songType" => new PqlFieldWords(L["PQL: Song type"], L["Arcade, Short Cut, Full Song or Remix"]),
            "channel" => new PqlFieldWords(L["Channel"], L["Where the song sits on the machine"]),
            "bpm" => OfASpeed(L["BPM"], L["Every speed the song reaches"], L),
            "slowestBpm" => OfASpeed(L["Slowest BPM"], L["Its slowest part"], L),
            "fastestBpm" => OfASpeed(L["Fastest BPM"], L["Its fastest part"], L),
            "bpmChanges" => new PqlFieldWords(L["Speed changes"], L["The song gets faster or slower on the way"])
            {
                IsYesOrNo = true
            },
            "duration" => new PqlFieldWords(L["Length"], L["How long the song runs"])
            {
                More = L["longer"], Less = L["shorter"]
            },
            "passDifficulty" => OfADifficulty(L["PQL: Pass difficulty"], L["How hard it is to pass for its level"], L),
            "scoreDifficulty" => OfADifficulty(L["PQL: Score difficulty"], L["How hard it is to score for its level"], L),
            "scoringLevel" => new PqlFieldWords(L["Scoring level"],
                L["How hard it is to score, as a level with a decimal"]) { More = L["harder"], Less = L["easier"] },
            "passed" => new PqlFieldWords(L["PQL: Passed"], L["You’ve passed it on this mix"]) { IsYesOrNo = true },
            "played" => new PqlFieldWords(L["PQL: Played"], L["You have a score on it, passed or not"])
            {
                IsYesOrNo = true
            },
            "grade" => OfAResult(L["Your grade"], L["Your best grade on it"], hasNames: true, L),
            "score" => OfAResult(L["PQL: Your score"], L["Your best score, up to {0}", 1_000_000.ToString("N0")],
                hasNames: false, L),
            "plate" => OfAResult(L["Your plate"], L["The plate on your best score"], hasNames: true, L),
            "passedOn" => OfMixes(L["Passed on"], L["The mixes you’ve passed it on. One that fits is enough"], L),
            "savedIn" => new PqlFieldWords(L["Saved in"], L["Your To Do list or your Favorites"])
            {
                HoldsSeveral = true
            },
            "countsIn" => new PqlFieldWords(L["Counts in"], L["It’s one of the charts your PUMBILITY is made of"])
            {
                HoldsSeveral = true
            },
            "recordedDays" => new PqlFieldWords(L["Days since your best"], L["How long ago you set your best score"])
            {
                More = L["longer ago"], Less = L["more lately"]
            },
            _ => new PqlFieldWords(field, "")
        };
    }

    private static PqlFieldWords OfMixes(string name, string holds, IStringLocalizer<App> L)
    {
        return new PqlFieldWords(name, holds)
        {
            More = L["newer"], Less = L["older"], Highest = L["PQL: newest"], Lowest = L["PQL: oldest"],
            HasNamesInOrder = true
        };
    }

    private static PqlFieldWords OfASpeed(string name, string holds, IStringLocalizer<App> L)
    {
        return new PqlFieldWords(name, holds) { More = L["faster"], Less = L["slower"] };
    }

    private static PqlFieldWords OfADifficulty(string name, string holds, IStringLocalizer<App> L)
    {
        return new PqlFieldWords(name, holds)
        {
            More = L["harder"], Less = L["easier"], Highest = L["hardest"], Lowest = L["easiest"], HasNamesInOrder = true
        };
    }

    private static PqlFieldWords OfAResult(string name, string holds, bool hasNames, IStringLocalizer<App> L)
    {
        return new PqlFieldWords(name, holds)
        {
            More = L["better"], Less = L["worse"], Highest = L["best"], Lowest = L["worst"], HasNamesInOrder = hasNames
        };
    }
}
