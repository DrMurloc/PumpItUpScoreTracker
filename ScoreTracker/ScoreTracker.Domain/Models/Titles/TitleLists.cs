using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Models.Titles.Rise;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles;

public static class TitleLists
{
    private static readonly bool PhoenixHasDifficulty =
        PhoenixTitleList.BuildList().Any(t => t is PhoenixDifficultyTitle);

    private static readonly bool Phoenix2HasDifficulty =
        Phoenix2TitleList.BuildList().Any(t => t is PhoenixDifficultyTitle);

    private static readonly IPhoenixTitleList PhoenixList = new StaticList(PhoenixTitleList.BuildList,
        PhoenixTitleList.GetTitleByName, PhoenixTitleList.BuildProgress);

    private static readonly IPhoenixTitleList Phoenix2List = new StaticList(Phoenix2TitleList.BuildList,
        Phoenix2TitleList.GetTitleByName, Phoenix2TitleList.BuildProgress);

    private static readonly IPhoenixTitleList RiseList = new RiseTitleList();
    private static readonly IPhoenixTitleList RiseArcadeList = new PumbilityLadderTitleList(MixEnum.RiseArcade);

    public static IPhoenixTitleList? For(MixEnum mix)
    {
        return mix switch
        {
            MixEnum.Phoenix => PhoenixList,
            MixEnum.Phoenix2 => Phoenix2List,
            MixEnum.Rise => RiseList,
            MixEnum.RiseArcade => RiseArcadeList,
            _ => null
        };
    }

    public static bool HasDifficultyTitles(MixEnum mix)
    {
        return mix switch
        {
            MixEnum.Phoenix => PhoenixHasDifficulty,
            MixEnum.Phoenix2 => Phoenix2HasDifficulty,
            _ => false
        };
    }

    private sealed class StaticList : IPhoenixTitleList
    {
        private readonly Func<IEnumerable<PhoenixTitle>> _list;
        private readonly Func<Name, PhoenixTitle> _byName;

        private readonly Func<IDictionary<Guid, Chart>, IEnumerable<RecordedPhoenixScore>, ISet<Name>,
            IEnumerable<PhoenixTitleProgress>> _progress;

        public StaticList(Func<IEnumerable<PhoenixTitle>> list, Func<Name, PhoenixTitle> byName,
            Func<IDictionary<Guid, Chart>, IEnumerable<RecordedPhoenixScore>, ISet<Name>,
                IEnumerable<PhoenixTitleProgress>> progress)
        {
            _list = list;
            _byName = byName;
            _progress = progress;
        }

        public IEnumerable<PhoenixTitle> BuildList()
        {
            return _list();
        }

        public PhoenixTitle GetTitleByName(Name name)
        {
            return _byName(name);
        }

        public IEnumerable<PhoenixTitleProgress> BuildProgress(IDictionary<Guid, Chart> charts,
            IEnumerable<RecordedPhoenixScore> attempts, ISet<Name> completedTitles)
        {
            return _progress(charts, attempts, completedTitles);
        }
    }
}
