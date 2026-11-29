using ScoreTracker.Domain.Records;

namespace ScoreTracker.Communities.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetBotAutocompleteQuery(BotAutocompleteRequest Request)
        : IQuery<IReadOnlyList<BotOptionChoice>>
    {
    }
}
