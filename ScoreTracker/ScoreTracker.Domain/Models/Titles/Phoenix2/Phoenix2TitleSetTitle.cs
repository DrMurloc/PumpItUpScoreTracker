using ScoreTracker.Domain.Models.Titles.Interface;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles.Phoenix2;

public sealed class Phoenix2TitleSetTitle : PhoenixTitle
{
    private readonly HashSet<Name> _memberCategories;

    public Phoenix2TitleSetTitle(Name name, string description, Name category,
        IEnumerable<Name> memberCategories, int required)
        : base(name, description, category, required)
    {
        _memberCategories = memberCategories.ToHashSet();
    }

    public override bool PopulatesFromDatabase => false;

    public bool CountsMember(PhoenixTitle title)
    {
        return title is ISpecificChartTitle && _memberCategories.Contains(title.Category);
    }
}
