using MediatR;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Queries;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.ChartDetails;

public sealed class SavedCharts(IMediator mediator)
{
    public Answer<HashSet<SavedChartRecord>> Lists { get; } = new();

    public async Task<HashSet<SavedChartRecord>?> ReadAsync()
    {
        return (await mediator.Send(new GetSavedChartsQuery())).ToHashSet();
    }

    public bool? Has(Guid chart, ChartListType list)
    {
        return Lists.Value?.Contains(new SavedChartRecord(list, chart));
    }

    public void Put(Guid chart, ChartListType list, bool isOn)
    {
        var saved = new SavedChartRecord(list, chart);
        if (isOn) Lists.Value?.Add(saved);
        else Lists.Value?.Remove(saved);
    }

    public async Task TurnAsync(Guid chart, ChartListType list, bool isOn)
    {
        Put(chart, list, isOn);
        try
        {
            if (isOn) await mediator.Send(new SaveChartToListCommand(list, chart));
            else await mediator.Send(new RemoveChartFromListCommand(list, chart));
        }
        catch
        {
            Put(chart, list, !isOn);
            throw;
        }
    }
}
