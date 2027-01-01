using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Tests.E2E.Site;

public sealed record Arrival(string? At = null, int Status = 200, KnownToday? Known = null);

public sealed record KnownToday(string Because, IReadOnlyList<string> Wrong)
{
    public bool IsAllThatIs(IReadOnlyList<string> wrong) => wrong.All(said => Wrong.Any(said.Contains)) && Wrong.All(each => wrong.Any(said => said.Contains(each)));
}

internal static partial class Addresses
{
    private const string LatestOfACommunity = "/Community/Leaderboard?Tab=Latest";
    private const string ForTheOwnerAlone = "/Admin";

    private static readonly Who[] Everybody = Enum.GetValues<Who>();
    private static readonly Who[] WhoeverIsSignedIn = [Who.TheOwnerOnADesktop, Who.APlayerOnAPhone];
    private static readonly Who[] AVisitor = [Who.SomebodySignedOutOnAPhone];
    private static readonly Who[] OnAPhone = [Who.APlayerOnAPhone, Who.SomebodySignedOutOnAPhone];

    private static readonly Dictionary<string, Func<MadeUpSite, object>> Values = new()
    {
        ["{*NotFoundPath}"] = _ => "this-route-does-not-exist",
        ["{artist}"] = _ => ChartSlugs.SlugifySong(Name.From(MadeUpSite.Artist)),
        ["{BoardId}"] = site => site.Board,
        ["{ChartTypeRoute}"] = _ => ChartType.Single,
        ["/Charts/{MixSlug}"] = _ => ChartSlugs.MixSlug(MixEnum.Phoenix),
        ["/Communities/Invite/{InviteCode}"] = _ => MadeUpSite.CommunityCode,
        ["/CommunityTools/Invite/{Code}"] = _ => MadeUpSite.ToolCode,
        ["/Components/{Name}"] = _ => "Dialog",
        ["{DifficultySlug}"] = _ => "s20",
        ["{Edition}"] = _ => "2026",
        ["{FromSlug}"] = _ => ChartSlugs.MixSlug(MixEnum.Phoenix),
        ["{Job}"] = _ => "rollup-season-stats",
        ["{LevelRoute}"] = _ => 21,
        ["{mix}"] = _ => ChartSlugs.MixSlug(MixEnum.Phoenix2),
        ["{MixSlug}"] = _ => ChartSlugs.MixSlug(MixEnum.Phoenix2),
        ["{Number}"] = _ => "Time",
        ["{Part}"] = _ => "Ratings",
        ["/Randomizer/Live/{Slug}"] = _ => MadeUpSite.Draw,
        ["/Randomizer/Settings/{Token}"] = _ => MadeUpSite.SettingsLink,
        ["/Rivals/Invite/{Code}"] = _ => MadeUpSite.RivalCode,
        ["{SeasonId}"] = site => site.Season,
        ["{SessionId}"] = site => site.Session,
        ["{SongSlug}"] = _ => ChartSlugs.SlugifySong(Name.From(MadeUpSite.Song)),
        ["{ToolId}"] = _ => MadeUpSite.Tool,
        ["{ToSlug}"] = _ => ChartSlugs.MixSlug(MixEnum.Phoenix2),
        ["{song}"] = _ => ChartSlugs.SlugifySong(Name.From(MadeUpSite.Song)),
        ["/Tournament/Join/{Token}"] = site => site.TournamentInvite,
        ["/Tournament/{TournamentId}/Match/{Slug}"] = site => site.Match,
        ["{TournamentId}"] = site => site.Tournament,
        ["{UserId}"] = site => site.Player,
        ["{UserIdParam}"] = site => site.Player,
        ["{version}"] = _ => MadeUpSite.Update,
        ["{Who}"] = _ => "somebody"
    };

    private static readonly string[] NeedACommunity = ["/Community/Discord", "/Community/Leaderboard", "/Community/Members", LatestOfACommunity];

    private static readonly Dictionary<(string Page, Who Who), Arrival> NotAtTheirOwn = new[]
    {
        On(Everybody, new Arrival(Status: 404), "/{*NotFoundPath}"),
        On(Everybody, new Arrival("/TierLists/*"), "/TierLists"),
        On(Everybody, new Arrival("https://www.youtube.com/*"), "/PhoenixToXXCalculator"),
        On(WhoeverIsSignedIn, new Arrival("/"), "/Welcome"),
        On(WhoeverIsSignedIn, new Arrival("/MarchOfMurlocs/Session/*/Edit"), "/MarchOfMurlocs/Record/{BoardId:guid}"),
        On([Who.TheOwnerOnADesktop], new Arrival("/Developers/*"), "/Developers"),
        On([Who.TheOwnerOnADesktop], new Arrival("/Mixes/*"), "/MixChanges", "/MixChanges/{FromSlug}/{ToSlug}"),
        On([Who.TheOwnerOnADesktop], new Arrival("/Player/*/Sessions"), "/UploadPhoenixScores"),
        On([Who.TheOwnerOnADesktop], new Arrival("/Tournament/*"), "/Tournament/Join/{Token:guid}"),
        On([Who.APlayerOnAPhone], new Arrival("/ChartRandomizer"), "/Tournament/Join/{Token:guid}"),
        On(OnAPhone, new Arrival("/Charts"), "/StepArtists"),
        On(OnAPhone, new Arrival(Status: 404), "/Player/{UserId:guid}/Recap/{Edition}"),
        On(AVisitor, new Arrival("/Welcome"), "/", "/Pumbility", "/Pumbility/Breakdown", "/Pumbility/Hardmode", "/Pumbility/Phoenix1", "/Pumbility/Pool"),
        On(AVisitor, new Arrival("/Login"), "/Account", "/Account/Merge", "/CommunityTools", "/Developers", "/Developers/{ToolId:guid}", "/Developers/{ToolId:guid}/api", "/Developers/{ToolId:guid}/code",
            "/Developers/{ToolId:guid}/insights", "/Developers/{ToolId:guid}/players", "/Developers/{ToolId:guid}/webhooks", "/Home", "/Setup", "/UploadPhoenixScores", "/UploadXXScores"),
        Broken(Everybody, "a song's name that is one long word doesn't break", SticksOut("<div.chart-hero-id>"), "/Charts/{MixSlug}/{SongSlug}/{DifficultySlug}"),
        Broken(OnAPhone, "a player's name that is one long word doesn't break", SticksOut("<div.ph-identity>"), "/Player/{UserIdParam:guid}"),
        Broken([Who.TheOwnerOnADesktop], "a player's name that is one long word doesn't break, and stands beside the reader's own too", SticksOut("<div.ph-identity>", "<span.rvl-h2h-who>"), "/Player/{UserIdParam:guid}"),
        Broken([Who.APlayerOnAPhone], "a player's name that is one long word doesn't break", SticksOut("<div.olb-rank-card.olb-row-me> > <span>"), "/Tournament/{TournamentId:guid}/Qualifiers"),
        Broken([Who.TheOwnerOnADesktop, Who.SomebodySignedOutOnAPhone], "a player's name that is one long word doesn't break", SticksOut("<div.olb-rank-card> > <span>"), "/Tournament/{TournamentId:guid}/Qualifiers"),
        Broken(OnAPhone, "a player's name that is one long word doesn't break, until the new Sessions page is Live", SticksOut("<div.d-flex.align-center.gap-3.mb-3> > <div>"), "/Player/{UserIdParam:guid}/Sessions"),
        Broken(WhoeverIsSignedIn, "a song's name that is one long word doesn't break", SticksOut("<span.bd-nodata-names>"), "/TierLists/{ChartTypeRoute}/{LevelRoute:int}/Breakdown"),
        Broken([Who.TheOwnerOnADesktop], "a rival's name that is one long word doesn't break", SticksOut("<div.rvl-row>"), "/Rivals"),
        Broken(OnAPhone, "it doesn't say how wide it is, so a phone shows it as small as a desktop does", [$"pixels wide on a phone of {EveryPage.Phone}"], "/Privacy"),
        Broken(AVisitor, "it asks who is signed in before it sends a visitor to sign in, until the new Account page is Live", Dies("UserNotLoggedInException"), "/Account/Data/Delete", "/Account/Data/Undo"),
        Broken([Who.APlayerOnAPhone], "nobody but its maker has the tool, and the page doesn't expect that, until the new Community Tools pages are Live", Dies("ToolNotFoundException"),
            "/Developers/{ToolId:guid}/code", "/Developers/{ToolId:guid}/players"),
        Broken([Who.APlayerOnAPhone], "nobody but its maker has the tool, and the page waits for it forever, until the new Community Tools pages are Live", ["still loading: ", "there is nothing on it"],
            "/Developers/{ToolId:guid}", "/Developers/{ToolId:guid}/api", "/Developers/{ToolId:guid}/insights", "/Developers/{ToolId:guid}/webhooks")
    }.SelectMany(each => each).ToDictionary(each => each.Visit, each => each.Arrival);

    public static IEnumerable<string> All => SitePages.All.Append(LatestOfACommunity);

    public static Arrival ArrivalOf(Visit visit)
    {
        var (page, who) = visit;
        if (NotAtTheirOwn.GetValueOrDefault((page, who)) is { } arrival) return arrival;
        if (who == Who.TheOwnerOnADesktop) return new Arrival();
        if (page.StartsWith(ForTheOwnerAlone, StringComparison.Ordinal)) return new Arrival(who == Who.APlayerOnAPhone ? "/" : "/Welcome");
        return new Arrival(Status: SitePages.IsHidden(page) ? 404 : 200);
    }

    public static string Of(string page, MadeUpSite site)
    {
        var plain = Constraint().Replace(page, "}");
        var address = Parameter().Replace(plain, found => ValueOf(plain, found.Value, site));
        if (!NeedACommunity.Contains(page)) return address;
        return $"{address}{(address.Contains('?') ? '&' : '?')}CommunityName={Uri.EscapeDataString(MadeUpSite.Community)}";
    }

    private static string ValueOf(string page, string parameter, MadeUpSite site)
    {
        var upToHere = page[..(page.IndexOf(parameter, StringComparison.Ordinal) + parameter.Length)];
        var value = Values.GetValueOrDefault(upToHere) ?? Values.GetValueOrDefault(parameter)
            ?? throw new InvalidOperationException($"say what to put here: {parameter} of {page}. It goes into {nameof(Addresses)}.{nameof(Values)}, and is something the made-up site holds.");
        return $"{value(site)}";
    }

    private static IEnumerable<((string Page, Who Who) Visit, Arrival Arrival)> On(Who[] visitors, Arrival arrival, params string[] pages) => pages.SelectMany(page => visitors.Select(who => ((page, who), arrival)));

    private static IEnumerable<((string Page, Who Who) Visit, Arrival Arrival)> Broken(Who[] visitors, string because, string[] wrong, params string[] pages) => On(visitors, new Arrival(Known: new KnownToday(because, wrong)), pages);

    private static string[] SticksOut(params string[] what) => what.Select(each => $"{each} sticks out of a phone").ToArray();

    private static string[] Dies(string of) => ["it shows the error bar", of];

    [GeneratedRegex(@":\w+\}")]
    private static partial Regex Constraint();

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex Parameter();
}
