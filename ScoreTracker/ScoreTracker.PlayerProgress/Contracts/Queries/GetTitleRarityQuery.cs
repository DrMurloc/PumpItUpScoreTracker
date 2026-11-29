using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetTitleRarityQuery(MixEnum Mix) : IQuery<TitleRarityRecord>;
