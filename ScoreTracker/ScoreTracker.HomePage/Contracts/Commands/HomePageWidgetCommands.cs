using MediatR;

namespace ScoreTracker.HomePage.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record AddHomePageWidgetCommand(Guid PageId, string WidgetType, string SizePreset,
    string? Title, string ConfigJson, int ConfigVersion) : IRequest<HomePageWidgetRecord>;

[ExcludeFromCodeCoverage]
public sealed record RemoveHomePageWidgetCommand(Guid WidgetId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record MoveHomePageWidgetCommand(Guid WidgetId, int NewOrdinal) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record SwapHomePageWidgetsCommand(Guid WidgetId, Guid TargetWidgetId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record ResizeHomePageWidgetCommand(Guid WidgetId, string SizePreset) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record RenameHomePageWidgetCommand(Guid WidgetId, string? Title) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record UpdateHomePageWidgetConfigCommand(Guid WidgetId, string ConfigJson, int ConfigVersion)
    : IRequest;

[ExcludeFromCodeCoverage]
public sealed record ReplaceHomePageWidgetsCommand(Guid PageId, IReadOnlyList<HomePageWidgetSpec> Widgets)
    : IRequest;
