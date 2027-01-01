using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed record PqlFieldHelp(PqlFieldGroup Group, string Sample)
{
    private static readonly IReadOnlyList<PqlField> FirstOverTheMixes =
    [
        PqlFields.Level, PqlFields.Passed, PqlFields.SongType, PqlFields.Grade, PqlFields.Skill, PqlFields.Bpm,
        PqlFields.Version, PqlFields.OnMix, PqlFields.PassedOn, PqlFields.SavedIn
    ];

    private static readonly IReadOnlyList<PqlField> FirstOverTheMixesSignedOut =
    [
        PqlFields.Level, PqlFields.SongType, PqlFields.Skill, PqlFields.Song, PqlFields.Artist, PqlFields.OnMix,
        PqlFields.DebutMix, PqlFields.PassDifficulty, PqlFields.Version, PqlFields.Bpm
    ];

    private static readonly IReadOnlyDictionary<PqlField, PqlFieldHelp> All = new Dictionary<PqlField, PqlFieldHelp>
    {
        [PqlFields.Level] = new(PqlFieldGroup.Chart, "S20")
        {
            First = 1, FirstSignedOut = 1,
            OtherWords = ["difficulty", "folder", "lvl", "players", "side", "sides"]
        },
        [PqlFields.Type] = new(PqlFieldGroup.Chart, "'Single'") { OtherWords = ["side", "mode"] },
        [PqlFields.Skill] = new(PqlFieldGroup.Chart, "'Twists'")
        {
            First = 5, FirstSignedOut = 3, OtherWords = ["badge", "tech", "pattern", "technique"]
        },
        [PqlFields.NoteCount] = new(PqlFieldGroup.Chart, "1200")
        {
            Step = 100, OtherWords = ["notes", "steps", "arrows"]
        },
        [PqlFields.Nps] = new(PqlFieldGroup.Chart, "12.5") { OtherWords = ["density", "dense", "stamina"] },
        [PqlFields.StepArtist] = new(PqlFieldGroup.Chart, "'NIMGO'")
        {
            OtherWords = ["steps", "stepmaker", "charter", "maker", "author"]
        },
        [PqlFields.Version] = new(PqlFieldGroup.Chart, "'1.02.0'")
        {
            First = 8, FirstSignedOut = 6, OtherWords = ["patch", "update", "release", "new"]
        },
        [PqlFields.OnMix] = new(PqlFieldGroup.Mixes, "'XX'")
        {
            OtherWords = ["mix", "game", "stood", "gone", "left", "was on"]
        },
        [PqlFields.EverLevel] = new(PqlFieldGroup.Mixes, "S17") { OtherWords = ["was", "used to be", "history"] },
        [PqlFields.Change] = new(PqlFieldGroup.Mixes, "'Uprated'")
        {
            LacksItOnPurpose = true,
            OtherWords = ["rerated", "rerate", "moved", "level change", "revived", "returned"]
        },
        [PqlFields.DebutMix] = new(PqlFieldGroup.Mixes, "'Fiesta'")
        {
            OtherWords = ["first", "since", "origin", "era", "came"]
        },
        [PqlFields.Debut] = new(PqlFieldGroup.Mixes, PqlFields.Yes) { OtherWords = ["new", "debuts"] },
        [PqlFields.Song] = new(PqlFieldGroup.Song, "'Good Night'")
        {
            First = 7, FirstSignedOut = 5, OtherWords = ["name", "title", "track", "music"]
        },
        [PqlFields.Artist] = new(PqlFieldGroup.Song, "'BanYa'")
        {
            FirstSignedOut = 9, OtherWords = ["band", "composer", "singer", "by"]
        },
        [PqlFields.SongType] = new(PqlFieldGroup.Song, "'Remix'")
        {
            First = 3, FirstSignedOut = 2, OtherWords = ["cut", "kind"]
        },
        [PqlFields.Channel] = new(PqlFieldGroup.Song, "'K-Pop'")
        {
            First = 9, FirstSignedOut = 7, OtherWords = ["genre", "category"]
        },
        [PqlFields.Bpm] = new(PqlFieldGroup.Song, "180")
        {
            First = 6, FirstSignedOut = 4, Step = 10, OtherWords = ["speed", "tempo", "fast", "slow"]
        },
        [PqlFields.SlowestBpm] = new(PqlFieldGroup.Song, "90") { Step = 10, OtherWords = ["speed"] },
        [PqlFields.FastestBpm] = new(PqlFieldGroup.Song, "200") { Step = 10, OtherWords = ["speed"] },
        [PqlFields.BpmChanges] = new(PqlFieldGroup.Song, PqlFields.No)
        {
            OtherWords = ["gimmick", "gimmicks", "soflan", "constant"]
        },
        [PqlFields.Duration] = new(PqlFieldGroup.Song, "2:10")
        {
            FirstSignedOut = 10, Step = 15, OtherWords = ["time", "long", "short", "minutes", "seconds"]
        },
        [PqlFields.PassDifficulty] = new(PqlFieldGroup.HowHard, "'Hard'")
        {
            FirstSignedOut = 8, OtherWords = ["tier"]
        },
        [PqlFields.ScoreDifficulty] = new(PqlFieldGroup.HowHard, "'Easy'") { OtherWords = ["tier"] },
        [PqlFields.ScoringLevel] = new(PqlFieldGroup.HowHard, "21.5") { OtherWords = ["decimal"] },
        [PqlFields.Passed] = new(PqlFieldGroup.You, PqlFields.No)
        {
            First = 2, OtherWords = ["cleared", "clear", "beaten", "done"]
        },
        [PqlFields.Played] = new(PqlFieldGroup.You, PqlFields.Yes) { OtherWords = ["tried"] },
        [PqlFields.Grade] = new(PqlFieldGroup.You, "'AA'")
        {
            First = 4, CouldMeanTheUnplayed = IsBelow, OtherWords = ["letter", "rank"]
        },
        [PqlFields.Score] = new(PqlFieldGroup.You, "990000")
        {
            Step = 5000, CouldMeanTheUnplayed = IsBelow, OtherWords = ["points", "result"]
        },
        [PqlFields.Plate] = new(PqlFieldGroup.You, "'PG'")
        {
            CouldMeanTheUnplayed = IsBelow, OtherWords = ["mark", "combo"]
        },
        [PqlFields.PassedOn] = new(PqlFieldGroup.You, "'XX'")
        {
            LacksItOnPurpose = true, OtherWords = ["cleared on", "elsewhere", "before"]
        },
        [PqlFields.SavedIn] = new(PqlFieldGroup.You, "'To Do'")
        {
            First = 10, LacksItOnPurpose = true, OtherWords = ["bookmark", "list", "favorite", "todo"]
        },
        [PqlFields.CountsIn] = new(PqlFieldGroup.You, "'PUMBILITY'")
        {
            LacksItOnPurpose = true, OtherWords = ["top50", "top", "best", "pool"]
        },
        [PqlFields.RecordedDays] = new(PqlFieldGroup.You, "30")
        {
            RoundOnes = [7, 30, 90, 180, 365], CouldMeanTheUnplayed = op => op is PqlOp.Above or PqlOp.AtLeast,
            OtherWords = ["days", "ago", "recent", "date", "lately"]
        }
    };

    private int? First { get; init; }

    private int? FirstSignedOut { get; init; }

    public decimal Step { get; private init; } = 1;

    public IReadOnlyList<decimal>? RoundOnes { get; private init; }

    public IReadOnlyList<string> OtherWords { get; private init; } = [];

    public bool LacksItOnPurpose { get; private init; }

    public Func<PqlOp, bool>? CouldMeanTheUnplayed { get; private init; }

    public static PqlFieldHelp Of(PqlField field)
    {
        return All[field];
    }

    public static int? PlaceOf(PqlField field, bool isSignedIn, bool offersEveryMix)
    {
        if (!offersEveryMix) return isSignedIn ? Of(field).First : Of(field).FirstSignedOut;
        var place = (isSignedIn ? FirstOverTheMixes : FirstOverTheMixesSignedOut).ToList().IndexOf(field);
        return place < 0 ? null : place + 1;
    }

    private static bool IsBelow(PqlOp op)
    {
        return op is PqlOp.Below or PqlOp.AtMost;
    }
}
