using System.Globalization;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using MachineChannel = ScoreTracker.SharedKernel.Enums.Channel;
using SongCut = ScoreTracker.SharedKernel.Enums.SongType;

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

    public bool AsksAboutTheBest { get; init; }

    public bool EveryChartHasOne { get; init; }

    public bool WaitsForEveryMix { get; init; }

    public bool HoldsMixes { get; init; }

    public bool HoldsSeveral { get; init; } = kind == PqlKind.List;

    public string? LabelWithEveryMix { get; init; }

    public Func<PqlRow, string?>? CreditOf { get; init; }

    public PqlValues? Values { get; init; }

    public Func<PqlRow, IReadOnlyList<string>?>? NamesOf { get; init; }

    public Func<PqlRow, (decimal Low, decimal High)?>? SpanOf { get; init; }

    public bool HasAnOrder => Kind is PqlKind.Level or PqlKind.Number or PqlKind.Length or PqlKind.Scale;

    public bool HoldsNames => Kind is PqlKind.Choice or PqlKind.List or PqlKind.Scale or PqlKind.Text;

    public bool Takes(PqlOp op)
    {
        if (Kind == PqlKind.YesNo) return op is PqlOp.Is or PqlOp.IsNot;
        return op.AsksForTheWhole() || (HasAnOrder && op.NeedsAnOrder()) || (HoldsNames && op.AsksForAPiece());
    }

    public bool TakesInSomeWay(PqlOp op)
    {
        return Takes(op) || op is PqlOp.Like or PqlOp.NotLike;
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

    private static readonly IReadOnlyList<string> TierNames =
        ["Overrated", "Very Easy", "Easy", "Medium", "Hard", "Very Hard", "Underrated"];

    public static readonly IReadOnlyDictionary<ChartType, string> TypeNames = new Dictionary<ChartType, string>
    {
        [ChartType.Single] = "Single",
        [ChartType.Double] = "Double",
        [ChartType.CoOp] = "Co-op",
        [ChartType.HalfDouble] = "Half-Double",
        [ChartType.SinglePerformance] = "Single Performance",
        [ChartType.DoublePerformance] = "Double Performance"
    };

    private static readonly IReadOnlyDictionary<SongCut, string> SongTypeNames = new Dictionary<SongCut, string>
    {
        [SongCut.Arcade] = "Arcade",
        [SongCut.ShortCut] = "Short Cut",
        [SongCut.FullSong] = "Full Song",
        [SongCut.Remix] = "Remix"
    };

    public static readonly IReadOnlyDictionary<PhoenixPlate, string> PlateNames =
        Enum.GetValues<PhoenixPlate>().ToDictionary(plate => plate, plate => plate.GetShorthand());

    public static readonly IReadOnlyDictionary<PhoenixLetterGrade, string> GradeNames =
        Enum.GetValues<PhoenixLetterGrade>().ToDictionary(grade => grade, grade => grade.GetName());

    public static readonly IReadOnlyDictionary<MixEnum, string> MixNames =
        Enum.GetValues<MixEnum>().ToDictionary(mix => mix, mix => mix.GetShortName());

    public const string ToDo = "To Do";
    public const string Favorites = "Favorites";
    public const string Pumbility = "PUMBILITY";

    private static readonly PqlValues Tiers = new(TierNames);

    private static readonly PqlValues Mixes = new(Enum.GetValues<MixEnum>().OrderBy(mix => mix.DisplayOrder())
        .Select(mix => MixNames[mix]).ToArray());

    public static readonly PqlField Level = new("level", "Level", PqlKind.Level) { EveryChartHasOne = true };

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
        LabelWithEveryMix = "Song artist",
        CreditOf = row => Printed(row.Song.Artist),
        NamesOf = row => Everybody(Artists.WhoMade(row.Song), row.Song.Artist)
    };

    public static readonly PqlField StepArtist = new("stepArtist", "Step artist", PqlKind.Text)
    {
        WaitsForEveryMix = true,
        NamesOf = row => Everybody(Artists.WhoStepped(row.Chart), row.Chart.StepArtist)
    };

    public static readonly PqlField NoteCount = new("noteCount", "Note count", PqlKind.Number)
    {
        SpanOf = row => At(row.Chart.NoteCount)
    };

    public static readonly PqlField Nps = new("nps", "Notes per second", PqlKind.Number)
    {
        Decimals = 1,
        SpanOf = row => At(AsPrinted(row.Facts.Nps))
    };

    public static readonly PqlField OnMix = new("onMix", "On mix", PqlKind.Scale)
    {
        WaitsForEveryMix = true,
        EveryChartHasOne = true,
        HoldsMixes = true,
        HoldsSeveral = true,
        Values = Mixes,
        NamesOf = row => row.Facts.Life.Select(chart => MixNames[chart.Mix]).ToArray()
    };

    public static readonly PqlField DebutMix = new("debutMix", "Debut mix", PqlKind.Scale)
    {
        WaitsForEveryMix = true,
        EveryChartHasOne = true,
        HoldsMixes = true,
        Values = Mixes,
        NamesOf = row => [MixNames[row.Chart.OriginalMix]]
    };

    public static readonly PqlField EverLevel = new("everLevel", "Ever at level", PqlKind.Level)
    {
        WaitsForEveryMix = true, EveryChartHasOne = true, HoldsSeveral = true
    };

    public static readonly PqlField Change = new("change", "Change", PqlKind.List)
    {
        WaitsForEveryMix = true,
        Values = new PqlValues([PqlLife.Uprated, PqlLife.Downrated, PqlLife.Back]),
        NamesOf = row => PqlLife.ChangesOf(row.Chart, row.Facts.Life)
    };

    public static readonly PqlField Debut = new("debut", "New in this mix", PqlKind.YesNo)
    {
        LabelWithEveryMix = "New on this mix",
        NamesOf = row => Answer(row.Chart.IsDebut)
    };

    public static readonly PqlField SongType = new("songType", "Song type", PqlKind.Choice)
    {
        Values = new PqlValues(SongTypeNames.Values.ToArray()),
        NamesOf = row => [SongTypeNames[row.Song.Type]]
    };

    public static readonly PqlField Channel = new("channel", "Channel", PqlKind.Choice)
    {
        Values = new PqlValues(Enum.GetValues<MachineChannel>().Select(channel => channel.GetName()).ToArray()),
        NamesOf = row => One(row.Song.Channel?.GetName())
    };

    public static readonly PqlField Bpm = new("bpm", "BPM", PqlKind.Number)
    {
        Decimals = 2,
        SpanOf = row => row.Song.Bpm is { } bpm ? (bpm.Min, bpm.Max) : null
    };

    public static readonly PqlField SlowestBpm = new("slowestBpm", "Slowest BPM", PqlKind.Number)
    {
        Decimals = 2,
        SpanOf = row => At(row.Song.Bpm?.Min)
    };

    public static readonly PqlField FastestBpm = new("fastestBpm", "Fastest BPM", PqlKind.Number)
    {
        Decimals = 2,
        SpanOf = row => At(row.Song.Bpm?.Max)
    };

    public static readonly PqlField BpmChanges = new("bpmChanges", "Speed changes", PqlKind.YesNo)
    {
        NamesOf = row => row.Song.Bpm is { } bpm ? Answer(bpm.Min != bpm.Max) : null
    };

    public static readonly PqlField Duration = new("duration", "Length", PqlKind.Length)
    {
        SpanOf = row => row.Song.Duration == TimeSpan.Zero ? null : At((int)row.Song.Duration.TotalSeconds)
    };

    public static readonly PqlField PassDifficulty = new("passDifficulty", "Pass difficulty", PqlKind.Scale)
    {
        Values = Tiers,
        NamesOf = row => TierOf(row.Facts.PassDifficulty)
    };

    public static readonly PqlField ScoreDifficulty = new("scoreDifficulty", "Score difficulty", PqlKind.Scale)
    {
        Values = Tiers,
        NamesOf = row => TierOf(row.Facts.ScoreDifficulty)
    };

    public static readonly PqlField ScoringLevel = new("scoringLevel", "Scoring level", PqlKind.Number)
    {
        Decimals = 1,
        SpanOf = row => At(AsPrinted(row.Facts.ScoringLevel))
    };

    public static readonly PqlField Passed = new("passed", "Passed", PqlKind.YesNo)
    {
        AboutThePlayer = true,
        AsksAboutTheBest = true,
        NamesOf = row => Answer(row.Pass != null)
    };

    public static readonly PqlField Played = new("played", "Played", PqlKind.YesNo)
    {
        AboutThePlayer = true,
        AsksAboutTheBest = true,
        NamesOf = row => Answer(row.Best != null)
    };

    public static readonly PqlField Plate = new("plate", "Your plate", PqlKind.Scale)
    {
        AboutThePlayer = true,
        AsksAboutTheBest = true,
        Values = new PqlValues(PlateNames.Values.ToArray()),
        NamesOf = row => row.Pass?.Plate is { } plate ? [PlateNames[plate]] : null
    };

    public static readonly PqlField Grade = new("grade", "Your grade", PqlKind.Scale)
    {
        AboutThePlayer = true,
        AsksAboutTheBest = true,
        Values = new PqlValues(GradeNames.Values.ToArray()),
        NamesOf = row => One(row.Pass?.Grade)
    };

    public static readonly PqlField Score = new("score", "Your score", PqlKind.Number)
    {
        AboutThePlayer = true,
        AsksAboutTheBest = true,
        SpanOf = row => At(row.Pass?.Score)
    };

    public static readonly PqlField RecordedDays = new("recordedDays", "Days since your best", PqlKind.Number)
    {
        AboutThePlayer = true,
        AsksAboutTheBest = true,
        SpanOf = row => At(row.Best?.DaysAgo)
    };

    public static readonly PqlField PassedOn = new("passedOn", "Passed on", PqlKind.Scale)
    {
        WaitsForEveryMix = true,
        AboutThePlayer = true,
        HoldsMixes = true,
        HoldsSeveral = true,
        Values = Mixes,
        NamesOf = row => row.Player.PassedOn.GetValueOrDefault(row.Chart.Id)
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
        NamesOf = row => row.CountsInPumbility ? [Pumbility] : null
    };

    public static readonly IReadOnlyList<PqlField> All =
    [
        Level,
        Type,
        Skill,
        NoteCount,
        Nps,
        StepArtist,
        Version,
        OnMix,
        DebutMix,
        EverLevel,
        Change,
        Debut,
        Song,
        Artist,
        SongType,
        Channel,
        Bpm,
        SlowestBpm,
        FastestBpm,
        BpmChanges,
        Duration,
        PassDifficulty,
        ScoreDifficulty,
        ScoringLevel,
        Passed,
        Played,
        Grade,
        Score,
        Plate,
        PassedOn,
        SavedIn,
        CountsIn,
        RecordedDays
    ];

    private static readonly IReadOnlyDictionary<PqlField, int> Places =
        All.Select((field, place) => (field, place)).ToDictionary(each => each.field, each => each.place);

    public static readonly IReadOnlyDictionary<string, PqlField> ByName =
        All.ToDictionary(field => field.Name, StringComparer.OrdinalIgnoreCase);

    public static int PlaceOf(PqlField field)
    {
        return Places[field];
    }

    public static string TypeOf(PqlSide side)
    {
        return TypeNames[side switch
        {
            PqlSide.Double => ChartType.Double,
            PqlSide.CoOp => ChartType.CoOp,
            _ => side.OneType() ?? ChartType.Single
        }];
    }

    private static string? Printed(Name? credit)
    {
        return credit == null || credit == Artists.NoCredit ? null : credit.Value.ToString();
    }

    private static IReadOnlyList<string>? Everybody(IEnumerable<Name> artists, Name? credit)
    {
        var names = artists.Select(artist => artist.ToString()).Append(Printed(credit)).OfType<string>()
            .DistinctBy(PqlText.Same, StringComparer.Ordinal).ToArray();
        return names.Length == 0 ? null : names;
    }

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
