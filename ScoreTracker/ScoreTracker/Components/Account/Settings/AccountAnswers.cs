using MediatR;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Localization;
using ScoreTracker.Web.Services.Theming;

namespace ScoreTracker.Web.Components.Account.Settings;

public sealed record AccountAnswers(User User, MixEnum Mix)
{
    private const string World = "World";

    public MixEnum? PinnedColors { get; init; }

    public MixEnum SiteColors => PinnedColors ?? Mix;

    public string? Language { get; init; }

    public PeerSourceSelection Peers { get; init; } = PeerSourceSelection.Default;

    public IReadOnlyList<string> PeerCommunities { get; init; } = Array.Empty<string>();

    public ScoreColorSettings ScoreColors { get; init; } = ScoreColorSettings.Default;

    public IReadOnlyDictionary<GlowRule, int> GlowNumbers { get; init; } = new Dictionary<GlowRule, int>();

    public bool ShowsDifficultyGlow { get; init; } = true;

    public bool ShowsHardmode { get; init; }

    public bool? RiseLinkChosen { get; init; }

    public bool HasScoreOnlyRiseOpens { get; init; }

    public bool IsRiseLinked => RiseLinkChosen ?? HasScoreOnlyRiseOpens;

    public bool IsRiseLinkedByScores => RiseLinkChosen == null && HasScoreOnlyRiseOpens;

    public bool SharesWithAllTools { get; init; }

    public IReadOnlyList<ToolReadingMe> Tools { get; init; } = Array.Empty<ToolReadingMe>();

    public IReadOnlyList<SignInWay> WaysIn { get; init; } = Array.Empty<SignInWay>();

    public Guid? Token { get; init; }

    public PendingAccountDeletion? Leaving { get; init; }

    public IReadOnlyList<StandingMerge> Merges { get; init; } = Array.Empty<StandingMerge>();

    public StandingMerge? MyMerge => Merges.FirstOrDefault(merge => merge.Retired != null);

    public static async Task<AccountAnswers> ReadAsync(User me, MixEnum mix, IMediator mediator)
    {
        var settingsRead = mediator.Send(new GetUserUiSettingsQuery());
        var toolsRead = mediator.Send(new GetToolsReadingMeQuery());
        var loginsRead = mediator.Send(new GetExternalLoginsQuery());
        var tokenRead = mediator.Send(new GetUserApiTokenQuery());
        var leavingRead = mediator.Send(new GetPendingAccountDeletionQuery(me.Id));
        var mergesRead = StandingMerge.OfAsync(me.Id, mediator);
        var accountRead = mediator.Send(new GetUserByIdQuery(me.Id));

        var settings = await settingsRead;
        var peers = PeerSourceSelection.Parse(Saved(PeerSourceSelection.SettingKey));
        var communitiesRead = CommunitiesAmong(peers, mediator);
        var riseLinkChosen = RiseLink.Choice(Saved(RiseLink.SettingKey));
        var scoreOnlyRiseOpensRead = riseLinkChosen == null ? RiseLinkProof.IsInTheScoresOf(me.Id, mediator) : Task.FromResult(false);

        var communities = await communitiesRead;
        return new AccountAnswers(await accountRead ?? me, mix)
        {
            PinnedColors = MixThemes.PinnedBy(Saved(MixThemes.OverrideSettingKey)),
            Language = SupportedCultures.ResolveClosest(Saved(UserSettingRequestCultureProvider.SettingKey)),
            Peers = peers with { CommunityIds = communities.Select(c => c.CommunityId).ToHashSet() },
            PeerCommunities = communities.Select(c => c.CommunityName.ToString()).ToArray(),
            ScoreColors = ScoreColorSettings.Parse(Saved(ScoreColorSettings.SettingKey)),
            ShowsDifficultyGlow = Saved(DifficultyGlow.SettingKey) == null,
            ShowsHardmode = HardmodeOptIn.IsOn(settings),
            RiseLinkChosen = riseLinkChosen,
            HasScoreOnlyRiseOpens = await scoreOnlyRiseOpensRead,
            WaysIn = WaysOf((await loginsRead).Select(login => login.LoginProviderName)),
            Token = await tokenRead,
            Leaving = await leavingRead,
            Merges = await mergesRead
        }.With(await toolsRead);

        string? Saved(string key) => settings.TryGetValue(key, out var value) ? value : null;
    }

    public AccountAnswers With(ToolsReadingMe tools)
    {
        return this with { SharesWithAllTools = tools.SharesWithAllTools, Tools = tools.Tools };
    }

    public async Task<AccountAnswers> WithWaysInAsync(IMediator mediator)
    {
        return this with { WaysIn = WaysOf((await mediator.Send(new GetExternalLoginsQuery())).Select(login => login.LoginProviderName)) };
    }

    public static SignInWay[] WaysOf(IEnumerable<string> providers)
    {
        return providers.Select(provider => Enum.TryParse<SignInWay>(provider, true, out var way) ? way : (SignInWay?)null)
            .OfType<SignInWay>().Distinct().Order().ToArray();
    }

    private static async Task<IReadOnlyList<CommunityOverviewRecord>> CommunitiesAmong(PeerSourceSelection peers, IMediator mediator)
    {
        if (peers.CommunityIds.Count == 0) return Array.Empty<CommunityOverviewRecord>();

        return (await mediator.Send(new GetMyCommunitiesQuery()))
            .Where(c => peers.CommunityIds.Contains(c.CommunityId))
            .OrderBy(c => c.CommunityName == World ? 2 : c.IsRegional ? 1 : 0).ThenBy(c => c.CommunityName.ToString())
            .ToArray();
    }
}
