using ScoreTracker.HomePage.Contracts;

namespace ScoreTracker.HomePage.Domain;

internal interface IHomePageRepository
{
    Task<IReadOnlyList<HomePageRecord>> GetPages(Guid userId, CancellationToken cancellationToken);

    Task CreatePage(Guid userId, HomePageRecord page, CancellationToken cancellationToken);

    Task UpdatePage(HomePageRecord page, CancellationToken cancellationToken);

    Task UpdatePageOrder(IReadOnlyList<(Guid PageId, int Ordinal, bool IsDefault)> pages,
        CancellationToken cancellationToken);

    Task DeletePage(Guid pageId, CancellationToken cancellationToken);

    Task AddWidget(Guid pageId, HomePageWidgetRecord widget, CancellationToken cancellationToken);

    Task UpdateWidget(HomePageWidgetRecord widget, CancellationToken cancellationToken);

    Task RemoveWidget(Guid widgetId, CancellationToken cancellationToken);

    Task SetWidgetOrdinals(IReadOnlyList<(Guid WidgetId, int Ordinal)> ordinals,
        CancellationToken cancellationToken);

    Task ReplaceWidgets(Guid pageId, IReadOnlyList<HomePageWidgetRecord> widgets,
        CancellationToken cancellationToken);
}
