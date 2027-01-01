using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPqlHelpQuery(IReadOnlyCollection<MixEnum> Mixes, Guid? UserId, string Text, int? Caret = null)
    : IQuery<PqlHelp>
{
    public GetPqlHelpQuery(MixEnum mix, Guid? userId, string text, int? caret = null) : this([mix], userId, text, caret)
    {
    }

    public string? Before { get; init; }

    public PqlHelpPlace? Pressed { get; init; }

    public PqlWish Asked { get; init; }

    public bool IsFinger { get; init; }

    public IReadOnlyList<string> Open { get; init; } = [];

    public IReadOnlyList<string> Recent { get; init; } = [];

    public IReadOnlyList<FilterLevel>? Levels { get; init; }

    public string? Add { get; init; }

    public string? Search { get; init; }

    public string? Opened { get; init; }

    public IReadOnlyList<PqlReadersWord> Fields { get; init; } = [];

    public bool CameByLink { get; init; }

    public bool OffersEveryMix { get; init; }

    public bool NeedsThePlayer { get; init; }

    public string? PlainSearch { get; init; }

    public Listed Of { get; init; }
}
