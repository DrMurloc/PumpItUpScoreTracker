using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.Services.Contracts;

public interface IBulkChartJsonParser
{
    BulkChartsParseResult Parse(string json);
}
