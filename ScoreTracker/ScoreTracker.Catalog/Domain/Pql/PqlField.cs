using System.Globalization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Domain.Pql;

internal enum PqlKind
{
    Level,
    Choice,
    List,
    Scale,
    Number,
    Length,
    Text,
    YesNo
}

internal sealed class PqlField(string name, string label, PqlKind kind)
{
    public string Name { get; } = name;

    public string Label { get; } = label;

    public PqlKind Kind { get; } = kind;

    public int Decimals { get; init; }

    public bool AboutThePlayer { get; init; }

    public PqlValues? Values { get; init; }

    public Func<PqlRow, IReadOnlyList<string>?>? NamesOf { get; init; }

    public Func<PqlRow, (decimal Low, decimal High)?>? SpanOf { get; init; }

    public bool HasAnOrder => Kind is PqlKind.Level or PqlKind.Number or PqlKind.Length or PqlKind.Scale;

    public bool HoldsNames => Kind is PqlKind.Choice or PqlKind.List or PqlKind.Scale or PqlKind.Text;

    public bool HoldsFixedNames => Kind is PqlKind.Choice or PqlKind.List or PqlKind.Scale;

    public bool Takes(PqlOp op)
    {
        if (Kind == PqlKind.YesNo) return op is PqlOp.Is or PqlOp.IsNot;
        return op.AsksForTheWhole() || (HasAnOrder && op.NeedsAnOrder()) || (HoldsNames && op.AsksForAPiece());
    }

    public override string ToString()
    {
        return Name;
    }
}

internal static class PqlFields
{
    public const string Yes = "true";
    public const string No = "false";

    private const string Uncredited = "Unknown";

    private static readonly IReadOnlyList<string> TierNames =
        ["Overrated", "Very Easy", "Easy", "Medium", "Hard", "Very Hard", "Underrated"];

    private static readonly IReadOnlyDictionary<ChartType, string> TypeNames = new Dictionary<ChartType, string>
    {
        [ChartType.Single] = "Single",
        [ChartType.Double] = "Double",
        [ChartType.CoOp] = "Co-op",
        [ChartType.HalfDouble] = "Half-Double",
        [ChartType.SinglePerformance] = "Single Performance",
        [ChartType.DoublePerformance] = "Double Performance"
    };

    private static readonly IReadOnlyDictionary<SongType, string> SongTypeNames = new Dictionary<SongType, string>
    {
        [SongType.Arcade] = "Arcade",
        [SongType.ShortCut] = "Short Cut",
        [SongType.FullSong] = "Full Song",
        [SongType.Remix] = "Remix"
    };

    private static readonly IReadOnlyDictionary<PhoenixPlate, string> PlateNames =
        Enum.GetValues<PhoenixPlate>().ToDictionary(plate => plate, plate => plate.GetShorthand());

    public static readonly IReadOnlyDictionary<PhoenixLetterGrade, string> GradeNames =
        Enum.GetValues<PhoenixLetterGrade>().ToDictionary(grade => grade, grade => grade.GetName());

    private const string ToDo = "To Do";
    private const string Favorites = "Favorites";
    private const string Pumbility = "PUMBILITY";

    private static readonly PqlValues Tiers = new(TierNames);

    public static readonly PqlField Level = new("level", "Level", PqlKind.Level);

    public static readonly PqlField Type = new("type", "Type", PqlKind.Choice)
    {
        Values = new PqlValues(TypeNames.Values.ToArray()),
        NamesOf = row => [TypeNames[row.Chart.Type]]
    };

    public static readonly PqlField Skill = new("skill", "Skill", PqlKind.List)
    {
        NamesOf = row => row.Facts.Skills.Count == 0 ? null : row.Facts.Skills
    };

    public static readonly PqlField Version = new("version", "Added in", PqlKind.Scale)
    {
        NamesOf = row => One(row.Chart.AddedIn?.Version)
    };

    public static readonly PqlField Song = new("song", "Song", PqlKind.Text)
    {
        NamesOf = row => [row.Song.Name.ToString()]
    };

    public static readonly PqlField Artist = new("artist", "Artist", PqlKind.Text)
    {
        NamesOf = row => row.Song.Artist.ToString() == Uncredited ? null : [row.Song.Artist.ToString()]
    };

    public static readonly PqlField Grade = new("grade", "Your grade", PqlKind.Scale)
    {
        AboutThePlayer = true,
        Values = new PqlValues(GradeNames.Values.ToArray()),
        NamesOf = row => One(row.Pass?.Grade)
    };

    public static readonly PqlField Score = new("score", "Your score", PqlKind.Number)
    {
        AboutThePlayer = true,
        SpanOf = row => At(row.Pass?.Score)
    };

    public static readonly PqlField RecordedDays = new("recordedDays", "Days since your best", PqlKind.Number)
    {
        AboutThePlayer = true,
        SpanOf = row => At(row.Best?.DaysAgo)
    };

    public static readonly PqlField SavedIn = new("savedIn", "Saved in", PqlKind.List)
    {
        AboutThePlayer = true,
        Values = new PqlValues([ToDo, Favorites]),
        NamesOf = ListsOf
    };

    public static readonly PqlField CountsIn = new("countsIn", "Counts in", PqlKind.List)
    {
        AboutThePlayer = true,
        Values = new PqlValues([Pumbility]),
        NamesOf = row => row.Player.Pumbility.Contains(row.Chart.Id) ? [Pumbility] : null
    };

    public static readonly IReadOnlyList<PqlField> All =
    [
        Level,
        Type,
        Skill,
        new PqlField("noteCount", "Note count", PqlKind.Number) { SpanOf = row => At(row.Chart.NoteCount) },
        new PqlField("nps", "Notes per second", PqlKind.Number)
        {
            Decimals = 1,
            SpanOf = row => At(AsPrinted(row.Facts.Nps))
        },
        Version,
        new PqlField("debut", "New in this mix", PqlKind.YesNo) { NamesOf = row => Answer(row.Chart.IsDebut) },
        Song,
        Artist,
        new PqlField("songType", "Song type", PqlKind.Choice)
        {
            Values = new PqlValues(SongTypeNames.Values.ToArray()),
            NamesOf = row => [SongTypeNames[row.Song.Type]]
        },
        new PqlField("channel", "Channel", PqlKind.Choice)
        {
            Values = new PqlValues(Enum.GetValues<Channel>().Select(channel => channel.GetName()).ToArray()),
            NamesOf = row => One(row.Song.Channel?.GetName())
        },
        new PqlField("bpm", "BPM", PqlKind.Number)
        {
            Decimals = 2,
            SpanOf = row => row.Song.Bpm is { } bpm ? (bpm.Min, bpm.Max) : null
        },
        new PqlField("slowestBpm", "Slowest BPM", PqlKind.Number)
        {
            Decimals = 2,
            SpanOf = row => At(row.Song.Bpm?.Min)
        },
        new PqlField("fastestBpm", "Fastest BPM", PqlKind.Number)
        {
            Decimals = 2,
            SpanOf = row => At(row.Song.Bpm?.Max)
        },
        new PqlField("bpmChanges", "Speed changes", PqlKind.YesNo)
        {
            NamesOf = row => row.Song.Bpm is { } bpm ? Answer(bpm.Min != bpm.Max) : null
        },
        new PqlField("duration", "Length", PqlKind.Length)
        {
            SpanOf = row => row.Song.Duration == TimeSpan.Zero ? null : At((int)row.Song.Duration.TotalSeconds)
        },
        new PqlField("passDifficulty", "Pass difficulty", PqlKind.Scale)
        {
            Values = Tiers,
            NamesOf = row => TierOf(row.Facts.PassDifficulty)
        },
        new PqlField("scoreDifficulty", "Score difficulty", PqlKind.Scale)
        {
            Values = Tiers,
            NamesOf = row => TierOf(row.Facts.ScoreDifficulty)
        },
        new PqlField("scoringLevel", "Scoring level", PqlKind.Number)
        {
            Decimals = 1,
            SpanOf = row => At(AsPrinted(row.Facts.ScoringLevel))
        },
        new PqlField("passed", "Passed", PqlKind.YesNo)
        {
            AboutThePlayer = true,
            NamesOf = row => Answer(row.Pass != null)
        },
        new PqlField("played", "Played", PqlKind.YesNo)
        {
            AboutThePlayer = true,
            NamesOf = row => Answer(row.Best != null)
        },
        Grade,
        Score,
        new PqlField("plate", "Your plate", PqlKind.Scale)
        {
            AboutThePlayer = true,
            Values = new PqlValues(PlateNames.Values.ToArray()),
            NamesOf = row => row.Pass?.Plate is { } plate ? [PlateNames[plate]] : null
        },
        SavedIn,
        CountsIn,
        RecordedDays
    ];

    public static readonly IReadOnlyDictionary<string, PqlField> ByName =
        All.ToDictionary(field => field.Name, StringComparer.OrdinalIgnoreCase);

    private static IReadOnlyList<string>? One(string? name)
    {
        return name == null ? null : [name];
    }

    private static IReadOnlyList<string> Answer(bool yes)
    {
        return [yes ? Yes : No];
    }

    private static IReadOnlyList<string>? TierOf(TierListCategory? tier)
    {
        return tier is null or TierListCategory.Unrecorded ? null : [TierNames[(int)tier.Value]];
    }

    private static IReadOnlyList<string>? ListsOf(PqlRow row)
    {
        var toDo = row.Player.ToDo.Contains(row.Chart.Id);
        var favorite = row.Player.Favorites.Contains(row.Chart.Id);
        if (toDo && favorite) return [ToDo, Favorites];
        return toDo ? [ToDo] : favorite ? [Favorites] : null;
    }

    private static (decimal Low, decimal High)? At(decimal? number)
    {
        return number is { } known ? (known, known) : null;
    }

    private static decimal? AsPrinted(IFormattable? number)
    {
        return number == null
            ? null
            : decimal.Parse(number.ToString("0.0", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
    }
}
