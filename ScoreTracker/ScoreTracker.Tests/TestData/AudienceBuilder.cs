using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Tests.TestData;

internal sealed class AudienceBuilder
{
    private readonly Dictionary<Name, IReadOnlyList<Guid>> _communities = [];
    private Guid[] _rivals = [];

    public static IPlayerVisibilityReader NobodyKnowsAnybody => new AudienceBuilder().BuildReader();

    public AudienceBuilder WithRivals(params Guid[] rivals)
    {
        _rivals = rivals;
        return this;
    }

    public AudienceBuilder WithCommunity(Name name, params Guid[] others)
    {
        _communities[name] = others;
        return this;
    }

    public PlayerAudience Build(Guid? reader)
    {
        if (reader == null) return PlayerAudience.Anonymous;
        var shared = _communities.SelectMany(community => community.Value.Select(member => (member, community.Key))).ToLookup(each => each.member, each => each.Key)
            .ToDictionary(member => member.Key, member => (IReadOnlyList<Name>)member.Order().ToArray());
        return new PlayerAudience(reader, shared, _rivals.ToHashSet()) { Communities = _communities.Keys.Order().ToArray() };
    }

    public IPlayerVisibilityReader BuildReader()
    {
        var visibility = new Mock<IPlayerVisibilityReader>();
        visibility.Setup(each => each.GetAudience(It.IsAny<Guid?>(), It.IsAny<CancellationToken>())).ReturnsAsync((Guid? reader, CancellationToken _) => Build(reader));
        return visibility.Object;
    }
}
