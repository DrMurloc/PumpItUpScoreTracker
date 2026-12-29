using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record MarkCardsCommand(Guid DrawId, IReadOnlyDictionary<Guid, DrawCardState> Marks) : IRequest<bool>;
}
