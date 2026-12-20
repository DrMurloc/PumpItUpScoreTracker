using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles;

public interface IPhoenixTitleList
{
    IEnumerable<PhoenixTitle> BuildList();

    PhoenixTitle GetTitleByName(Name name);

    IEnumerable<PhoenixTitleProgress> BuildProgress(IDictionary<Guid, Chart> charts,
        IEnumerable<RecordedPhoenixScore> attempts, ISet<Name> completedTitles);
}
