using MediatR;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Communities.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record HandleBotInteractionCommand(BotInteraction Interaction) : IRequest<BotReply>
    {
    }
}
