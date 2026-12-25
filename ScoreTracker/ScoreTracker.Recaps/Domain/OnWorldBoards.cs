using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain;

internal sealed record OnWorldBoards(
    IReadOnlyDictionary<MixEnum, ILookup<Guid, AccountPlacement>> Places,
    ILookup<Guid, AccountOnBoard> Names)
{
    public static readonly OnWorldBoards Nobody = new(new Dictionary<MixEnum, ILookup<Guid, AccountPlacement>>(),
        Array.Empty<AccountOnBoard>().ToLookup(name => name.UserId));
}
