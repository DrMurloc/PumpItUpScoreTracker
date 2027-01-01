using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record CreditPiece(string Words, Name? Person = null, string? Address = null);

[ExcludeFromCodeCoverage]
public sealed record PersonInShort(Name Name, string? Address, int Made);
