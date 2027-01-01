using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Contracts;

public abstract record PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record NotOneVideo(UpdateChart Chart, IReadOnlyList<PatchVideoRecord> Videos) : PatchDisagreement;

[ExcludeFromCodeCoverage]
public sealed record VideoOfNoChart(PatchVideoRecord Video, UpdateChart? Chart) : PatchDisagreement;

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
public sealed record PatchVideoRecord(string Id, string Title);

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
