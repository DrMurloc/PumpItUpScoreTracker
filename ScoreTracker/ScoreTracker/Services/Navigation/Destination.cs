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

public sealed record DestinationTexts(string Label, string Line, string SearchWords)
{
    public string? OldLabel { get; init; }
}

public sealed record DestinationMove(FeatureToggle Toggle, string Address, Func<IStringLocalizer<App>, string> Name)
{
    public Func<IStringLocalizer<App>, string>? Line { get; init; }
}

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

    public string? Beside { get; init; }

    public DestinationSection? Section { get; init; }

    public Func<MixEnum, bool> IsOn { get; init; } = _ => true;

    public bool NeedsAccount { get; init; }

    public bool InVisitorsMenu { get; init; }

    public bool VisitorsOnly { get; init; }

    public bool SignedInOnly { get; init; }

    public bool NeedsRecap { get; init; }

    public FeatureToggle? Toggle { get; init; }

    public FeatureToggle? GoneWith { get; init; }

    public DestinationMove? MovesTo { get; init; }

    public IReadOnlyList<string> AlsoAt { get; init; } = Array.Empty<string>();

    public Destination WhereItIsFor(DestinationViewer viewer)
    {
        return MovesTo is { } move && viewer.Sees(move.Toggle)
            ? this with { Address = move.Address, Texts = (l, mix) => CalledAnew(move, l, mix) }
            : this;
    }

    private DestinationTexts CalledAnew(DestinationMove move, IStringLocalizer<App> l, MixEnum mix)
    {
        var before = Texts(l, mix);
        var name = move.Name(l);
        return new DestinationTexts(name, move.Line?.Invoke(l) ?? before.Line, before.SearchWords)
        {
            OldLabel = name == before.Label ? null : before.Label
        };
    }

    public string AddressFor(Guid me)
    {
        return Address.Replace(Me, me.ToString());
    }
}
