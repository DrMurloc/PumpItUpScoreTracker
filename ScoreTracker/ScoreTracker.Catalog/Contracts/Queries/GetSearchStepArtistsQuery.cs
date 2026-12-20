using System.Diagnostics.CodeAnalysis;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSearchStepArtistsQuery(MixEnum Mix)
    : IQuery<IReadOnlyList<ChartSearchVocabularyEntry>>;
