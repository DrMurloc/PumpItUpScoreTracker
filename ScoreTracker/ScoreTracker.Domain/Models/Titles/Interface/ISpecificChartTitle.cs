using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles.Interface
{
    public interface ISpecificChartTitle
    {
        Name SongName { get; }

        PhoenixLetterGrade? MinimumGrade { get; }

        bool AppliesToChart(Chart chart);
    }
}
