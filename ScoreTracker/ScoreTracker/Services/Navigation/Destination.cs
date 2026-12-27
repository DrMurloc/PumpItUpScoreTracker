using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services.Navigation;

public enum DestinationGroup
{
    SongsAndCharts,
    Calculators,
    MyProgress,
    Compete,
    Leaderboards,
    Community,
    About,
    Account
}

public enum DestinationSection
{
    PiuScoresLeaderboards,
    OfficialLeaderboards,
    YourData
}

public sealed record DestinationTexts(string Label, string Line, string SearchWords);

public sealed record DestinationViewer(bool IsSignedIn, bool HasRecap, Func<FeatureToggle, bool> Sees);

public sealed record Destination(
    string Id,
    string Address,
    DestinationGroup Group,
    string Icon,
    Func<IStringLocalizer<App>, MixEnum, DestinationTexts> Texts)
{
    public const string Me = "{me}";

    public int? MenuOrder { get; init; }

    public string? Under { get; init; }

    public DestinationSection? Section { get; init; }

    public Func<MixEnum, bool> IsOn { get; init; } = _ => true;

    public bool NeedsAccount { get; init; }

    public bool InVisitorsMenu { get; init; }

    public bool VisitorsOnly { get; init; }

    public bool SignedInOnly { get; init; }

    public bool NeedsRecap { get; init; }

    public FeatureToggle? Toggle { get; init; }

    public FeatureToggle? GoneWith { get; init; }

    public (FeatureToggle Toggle, string Address)? MovesTo { get; init; }

    public IReadOnlyList<string> AlsoAt { get; init; } = Array.Empty<string>();

    public Destination WhereItIsFor(DestinationViewer viewer)
    {
        return MovesTo is var (toggle, address) && viewer.Sees(toggle) ? this with { Address = address } : this;
    }

    public string AddressFor(Guid me)
    {
        return Address.Replace(Me, me.ToString());
    }
}
