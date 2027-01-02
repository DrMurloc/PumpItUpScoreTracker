using System.Globalization;
using MediatR;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Localization;
using MudBlazor;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Services.Search;

namespace ScoreTracker.Web.Services.Navigation;

public sealed class PanelModelFactory(
    IMediator mediator,
    ICurrentUserAccessor currentUser,
    FeatureGate features,
    SearchFiles files,
    AdminNews news,
    IMemoryCache cache,
    IStringLocalizer<App> l)
{
    private const string TierLists = "tier-lists";
    private const string Communities = "communities";
    private const string Home = "home";
    private const string Login = "login";
    private const string Weekly = "weekly-charts";
    private const string Pumbility = "pumbility";
    private const string Charts = "charts";
    private const string World = "World";
    private const string UsualFolder = "Double/18";
    private const int CommunitiesInTheMenu = 3;
    private const int PagesToStartWith = 6;

    private static readonly TimeSpan CommunitiesTtl = TimeSpan.FromMinutes(5);

    private static readonly string[] NeverKept = { Home, Login, "logout" };

    private static readonly string[] Importers = { "import-scores", "upload-xx-scores" };

    private static readonly string[] StartOfAPlayer =
        Importers.Concat(new[] { Pumbility, TierLists, Weekly, "titles", Communities, Charts }).ToArray();

    private static readonly string[] StartOfAVisitor =
        new[] { TierLists, Weekly, Charts, "official-leaderboards-rankings", "pumbility-calculator" }
            .Concat(Importers).ToArray();

    public async Task<PanelModel> BuildAsync(ShellViewModel shell, CancellationToken cancellationToken = default)
    {
        var mix = shell.CurrentMix;
        var language = SupportedCultures.Normalize(CultureInfo.CurrentUICulture.Name);
        var songs = files.SongsAddress(mix, cancellationToken);
        var destinations = files.DestinationsAddress(mix, language, cancellationToken);
        var communitiesRead = OwnCommunities(shell.UserId, cancellationToken);
        var levels = Levels(shell.UserId, mix, cancellationToken);
        await Task.WhenAll(songs, destinations, communitiesRead, levels);

        var communities = await communitiesRead;
        var viewer = new DestinationViewer(shell.IsLoggedIn, shell.HasRecap, features.IsOn);
        var offered = Destinations.Offered(mix, viewer).ToDictionary(d => d.Id);
        var pages = new SearchDestinationsBuilder(l, mix, language);
        var tournaments = shell.HighlightedEvents.Where(t => !t.IsMoM).Select(PageOf).ToArray();
        var folder = (shell.LastFolder ?? UsualFolder).Split('/');
        var importer = offered[Importers.Single(offered.ContainsKey)];

        return new PanelModel(
            shell,
            shell.IsLoggedIn ? currentUser.User.Name.ToString() : string.Empty,
            importer.Id,
            importer.Address,
            Entries(shell, viewer, communities, tournaments).ToLookup(e => e.Group, e => e.Entry),
            (shell.IsLoggedIn ? StartOfAPlayer : StartOfAVisitor).Where(offered.ContainsKey).Take(PagesToStartWith)
            .Select(id => pages.PageOf(offered[id], shell.IsLoggedIn)).ToArray(),
            SlotsOf(shell, offered).ToArray(),
            new PanelFacts(shell.UserId, HasFolders(shell), await songs, await destinations, $"/Search/People/{ChartSlugs.MixSlug(mix)}",
                new Dictionary<string, string>
                {
                    [Destination.Me] = shell.UserId?.ToString() ?? OwnPageRedirectController.Me,
                    ["{type}"] = folder[0],
                    ["{level}"] = folder[1]
                },
                Destinations.All.Where(d => d.NeedsRecap && !shell.HasRecap).Select(d => d.Id).ToArray(),
                communities, await levels, tournaments) { Elsewhere = files.ElsewhereAddress(mix) })
        {
            Here = WorthKeeping(shell, offered.ContainsKey, tournaments),
            Admin = currentUser.IsLoggedInAsAdmin ? news.AtAGlance() : null
        };
    }

    private IEnumerable<(DestinationGroup Group, PanelEntry Entry)> Entries(ShellViewModel shell,
        DestinationViewer viewer, IReadOnlyList<string> communities, IReadOnlyList<SearchPage> tournaments)
    {
        var here = Here(shell);
        foreach (var destination in Destinations.Menu(shell.CurrentMix, viewer))
        {
            yield return (destination.Group, new PanelEntry(destination.Id,
                destination.Texts(l, shell.CurrentMix).Label,
                destination.AddressFor(shell.UserId ?? Guid.Empty), destination.Icon)
            {
                Section = destination.Section,
                IsHere = destination.Id == here
            });
            if (destination.Id != Communities) continue;
            foreach (var name in communities.Take(CommunitiesInTheMenu))
                yield return (destination.Group,
                    new PanelEntry(IdOfCommunity(name), name,
                        $"/Community/Leaderboard?CommunityName={Uri.EscapeDataString(name)}", destination.Icon)
                    {
                        IsSetIn = true,
                        IsHere = IdOfCommunity(name) == here
                    });
        }

        foreach (var tournament in tournaments)
            yield return (DestinationGroup.Compete,
                new PanelEntry(tournament.Id, tournament.Name, tournament.To, tournament.Icon));

        if (!shell.IsLoggedIn)
            yield return (DestinationGroup.MyProgress,
                new PanelEntry("login", l["Sign in"], "/Login", Icons.Material.Filled.Login)
                    { Note = l["For PUMBILITY, sessions and imports"] });
    }

    private IEnumerable<PanelEntry> SlotsOf(ShellViewModel shell, IReadOnlyDictionary<string, Destination> offered)
    {
        var slots = shell.IsLoggedIn
            ? new[] { Home, TierLists, Weekly, offered.ContainsKey(Pumbility) ? Pumbility : Charts }
            : new[] { TierLists, Weekly, Charts, Login };
        return slots.Where(offered.ContainsKey).Select(id => offered[id]).Select(destination =>
        {
            var beside = offered.Values.Where(other => other.Beside == destination.Id).Select(other => other.Address).ToArray();
            return new PanelEntry(destination.Id, NameOnASlot(destination, shell.CurrentMix), destination.Address, destination.Icon)
            {
                IsHere = beside.Prepend(destination.Address).Any(address => IsAtOrUnder(shell.ActivePath, address)),
                AlsoAt = beside.Length == 0 ? null : string.Join(' ', beside)
            };
        });
    }

    private string NameOnASlot(Destination destination, MixEnum mix)
    {
        return destination.Id switch
        {
            Home => l["Bottom bar: Home"],
            TierLists => l["Bottom bar: Tiers"],
            Weekly => l["Bottom bar: Weekly"],
            Login => l["Bottom bar: Sign in"],
            _ => destination.Texts(l, mix).Label
        };
    }

    private static bool IsAtOrUnder(string path, string address)
    {
        var own = path.TrimEnd('/');
        return address == "/"
            ? own.Length == 0
            : $"{own}/".StartsWith($"{address}/", StringComparison.OrdinalIgnoreCase);
    }

    private SearchPage PageOf(TournamentRecord tournament)
    {
        var to = tournament.Type == TournamentType.Stamina
            ? $"/Tournament/Stamina/{tournament.Id}"
            : tournament.LinkOverride?.ToString() ?? $"/Tournament/{tournament.Id}/Qualifiers";
        return new SearchPage($"tournament:{tournament.Id}", to, Icons.Material.Filled.Event, tournament.Name,
            string.Empty, new[] { l["Tournament"].Value }, l["Compete"], null, true, false, null);
    }

    private async Task<IReadOnlyList<string>> OwnCommunities(Guid? userId, CancellationToken cancellationToken)
    {
        if (userId == null) return Array.Empty<string>();
        return (await cache.GetOrCreateAsync($"{nameof(PanelModelFactory)}__Communities__{userId}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CommunitiesTtl;
            return (await mediator.Send(new GetMyCommunitiesQuery(), cancellationToken))
                .OrderByDescending(c => c.MemberCount).ThenBy(c => c.CommunityName.ToString())
                .Select(c => c.CommunityName.ToString()).Where(name => name != World).ToArray();
        }))!;
    }

    private async Task<IReadOnlyDictionary<string, int>> Levels(Guid? userId, MixEnum mix,
        CancellationToken cancellationToken)
    {
        if (userId == null) return new Dictionary<string, int>();
        var stats = await mediator.Send(new GetPlayerStatsQuery(userId.Value, mix), cancellationToken);
        return new Dictionary<string, int>
        {
            ["s"] = (int)Math.Round(stats.SinglesCompetitiveLevel),
            ["d"] = (int)Math.Round(stats.DoublesCompetitiveLevel)
        };
    }

    private static string? Here(ShellViewModel shell)
    {
        var path = shell.ActivePath.TrimEnd('/');
        if ($"{path}/".StartsWith("/TierLists/", StringComparison.OrdinalIgnoreCase)) return TierLists;
        return Destinations.At(path, shell.UserId)?.Id ?? CommunityAt(shell);
    }

    private static string? WorthKeeping(ShellViewModel shell, Func<string, bool> isOffered,
        IEnumerable<SearchPage> tournaments)
    {
        var path = shell.ActivePath.TrimEnd('/');
        if (path.Split('/') is ["", var root, var side, var level] &&
            root.Equals("TierLists", StringComparison.OrdinalIgnoreCase))
            return HasFolders(shell) && ChartTypeCategories.TryParse(side, out var category) &&
                   int.TryParse(level, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                ? $"{SearchFolders.LetterOf(category)}{number}"
                : null;
        if (Destinations.At(shell.ReturnUrl, shell.UserId) is not { Id: var here })
            return CommunityAt(shell) ??
                   tournaments.FirstOrDefault(t => t.To.Equals(path, StringComparison.OrdinalIgnoreCase))?.Id;
        return !isOffered(here) || NeverKept.Contains(here) || (here == TierLists && HasFolders(shell)) ? null : here;
    }

    private static bool HasFolders(ShellViewModel shell)
    {
        return !shell.CurrentMix.UsesLegacyScoring();
    }

    private static string? CommunityAt(ShellViewModel shell)
    {
        var query = shell.ReturnUrl.Split('?', 2).ElementAtOrDefault(1);
        return shell.ActivePath.TrimEnd('/').Equals("/Community/Leaderboard", StringComparison.OrdinalIgnoreCase) &&
               QueryHelpers.ParseQuery(query).TryGetValue("CommunityName", out var name)
            ? IdOfCommunity(name.ToString())
            : null;
    }

    private static string IdOfCommunity(string name)
    {
        return name == World ? "communities-world" : $"community:{name}";
    }
}
