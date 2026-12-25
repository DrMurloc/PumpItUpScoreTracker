using MediatR;

namespace ScoreTracker.Catalog.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record CountSearchCommand(SearchEnd Ended, bool IsQuestion, bool IsPhone) : IRequest;
