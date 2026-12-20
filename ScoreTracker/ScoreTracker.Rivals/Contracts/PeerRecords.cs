using ScoreTracker.Domain.Models;

namespace ScoreTracker.Rivals.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PeerListEntry(
    User User,
    double Level,
    bool IsRival,
    IReadOnlyList<string> Communities,
    bool IsCompetitive,
    bool IsPumbility,
    bool IsClubmate);

[ExcludeFromCodeCoverage]
public sealed record PeerList(
    IReadOnlyList<PeerListEntry> Players,
    IReadOnlyList<RivalSubject> BoardOnlyRivals,
    int Total,
    double MyLevel);

[ExcludeFromCodeCoverage]
public sealed record PeerSourceOption(
    PeerSourceKind Kind,
    Guid? CommunityId,
    string Name,
    bool IsRegional,
    bool IsWorld,
    bool Available,
    IReadOnlySet<PeerVoice> SinglesMembers,
    IReadOnlySet<PeerVoice> DoublesMembers,
    int BoardOnlyRivals);

[ExcludeFromCodeCoverage]
public sealed record PeerSourceCatalog(IReadOnlyList<PeerSourceOption> Options)
{
    public static PeerSourceCatalog Empty { get; } = new(Array.Empty<PeerSourceOption>());
}
