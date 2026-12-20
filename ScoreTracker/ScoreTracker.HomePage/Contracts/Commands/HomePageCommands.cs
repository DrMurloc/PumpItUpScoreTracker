using MediatR;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.HomePage.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record CreateHomePageCommand(Name Name) : IRequest<HomePageRecord>;

[ExcludeFromCodeCoverage]
public sealed record RenameHomePageCommand(Guid PageId, Name Name) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record DeleteHomePageCommand(Guid PageId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record ReorderHomePageCommand(Guid PageId, int NewOrdinal) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record SetDefaultHomePageCommand(Guid PageId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record SetHomePageMixCommand(Guid PageId, MixEnum? DefaultMix) : IRequest;
