using System;
using System.Collections.Generic;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.HomeWidgets;

public sealed record CommunityHighlightsConfig
{
    public MixEnum? Mix { get; set; }

    public IReadOnlyList<string> Communities { get; set; } = Array.Empty<string>();

    public bool IncludeOwnWins { get; set; } = true;

    public bool IncludeRivals { get; set; }

    public bool IncludeCommunities { get; set; } = true;
}
