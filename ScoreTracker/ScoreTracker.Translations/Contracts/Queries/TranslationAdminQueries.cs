using ScoreTracker.Translations.Contracts;

namespace ScoreTracker.Translations.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetTranslationPipelineStatusQuery : IQuery<TranslationPipelineStatusRecord>;

[ExcludeFromCodeCoverage]
public sealed record GetTranslationSummaryQuery : IQuery<TranslationSummaryRecord>;

[ExcludeFromCodeCoverage]
public sealed record GetRetranslationCostEstimateQuery : IQuery<RetranslationEstimateRecord>;
