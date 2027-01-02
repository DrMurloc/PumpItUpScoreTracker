using System.Text.Json.Serialization;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Contracts;

[JsonDerivedType(typeof(NotOneVideo), nameof(NotOneVideo))]
[JsonDerivedType(typeof(VideoOfNoChart), nameof(VideoOfNoChart))]
[JsonDerivedType(typeof(ChartsFromVideosAlone), nameof(ChartsFromVideosAlone))]
[JsonDerivedType(typeof(VideosOfNoSong), nameof(VideosOfNoSong))]
[JsonDerivedType(typeof(OtherChartsOnTheBoards), nameof(OtherChartsOnTheBoards))]
[JsonDerivedType(typeof(NotOneBoardSong), nameof(NotOneBoardSong))]
[JsonDerivedType(typeof(TwoSpeeds), nameof(TwoSpeeds))]
[JsonDerivedType(typeof(NothingSays), nameof(NothingSays))]
[JsonDerivedType(typeof(KoreanNameTaken), nameof(KoreanNameTaken))]
[JsonDerivedType(typeof(SomethingLikeIt), nameof(SomethingLikeIt))]
[JsonDerivedType(typeof(SeveralInTheCatalog), nameof(SeveralInTheCatalog))]
[JsonDerivedType(typeof(OtherChartsOnPhoenix2), nameof(OtherChartsOnPhoenix2))]
[JsonDerivedType(typeof(OnOtherMixes), nameof(OnOtherMixes))]
[JsonDerivedType(typeof(SameNameByAnother), nameof(SameNameByAnother))]
[JsonDerivedType(typeof(RiseSinglesLeft), nameof(RiseSinglesLeft))]
[JsonDerivedType(typeof(PairLeftOpen), nameof(PairLeftOpen))]
[JsonDerivedType(typeof(NoticeUnread), nameof(NoticeUnread))]
[JsonDerivedType(typeof(SongsMissing), nameof(SongsMissing))]
[JsonDerivedType(typeof(NotOnRise), nameof(NotOnRise))]
[JsonDerivedType(typeof(ChangedSince), nameof(ChangedSince))]
[JsonDerivedType(typeof(NotWritten), nameof(NotWritten))]
public abstract record PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record NotOneVideo(UpdateChart Chart, IReadOnlyList<PatchVideoRecord> Videos) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record VideoOfNoChart(PatchVideoRecord Video, UpdateChart? Chart) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record ChartsFromVideosAlone : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record VideosOfNoSong(string Song, IReadOnlyList<PatchVideoRecord> Videos, IReadOnlyList<UpdateChart> Charts) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record OtherChartsOnTheBoards(IReadOnlyList<UpdateChart> OnlyOnTheBoards, IReadOnlyList<UpdateChart> OnlyInTheUpdate) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record NotOneBoardSong(IReadOnlyList<string> OnTheBoards) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record TwoSpeeds(string? Notice, IReadOnlyList<(string Bpm, int Videos)> InVideos) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record NothingSays(PatchDetail What, IReadOnlyList<UpdateChart> Charts) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record KoreanNameTaken(string KoreanName, IReadOnlyList<string> By) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record SomethingLikeIt(IReadOnlyList<string> Names) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record SeveralInTheCatalog(IReadOnlyList<string> Names) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record OtherChartsOnPhoenix2(IReadOnlyList<UpdateChart> OnlyInTheCatalog, IReadOnlyList<UpdateChart> OnlyInTheUpdate) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record OnOtherMixes(IReadOnlyList<MixEnum> Mixes) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record SameNameByAnother(string Name, string Artist) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record RiseSinglesLeft(IReadOnlyList<int> Levels) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record PairLeftOpen(UpdateChart Chart, IReadOnlyList<int> RiseLevels) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record NoticeUnread(string Words) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record SongsMissing(int Promised, int Listed) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record NotOnRise(UpdateChart? Chart, IReadOnlyList<UpdateChart> Others) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record ChangedSince(IReadOnlyList<PatchChange> Changes) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record NotWritten(string Why) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record PatchVideoRecord(string Id, string Title)
{
    public string? StepArtist { get; init; }

    public string? Channel { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record PatchChange(PatchFact What, UpdateChart? Chart, string Was, string? Is);

public enum PatchFact
{
    KoreanName,
    Artist,
    Channel,
    Bpm,
    Type,
    Length,
    Jacket,
    Chart,
    Video,
    StepArtist,
    Place
}

public enum PatchDetail
{
    KoreanName,
    Jacket,
    Artist,
    Bpm,
    Length,
    Charts,
    StepArtist
}
