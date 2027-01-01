using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public enum Stop
{
    Stops,
    HasToBeUp,
    GoesOn
}

public sealed record OutsideServer(string Id, string Name, bool IsAtTheLeft, string What, RemoteServer? Measured = null);

public sealed record Hangs(string From, string To, Stop How, Func<DateTimeOffset, string> Says)
{
    public Hangs(string from, string to, Stop how, string says) : this(from, to, how, _ => says)
    {
    }

    public string InAWord => How switch { Stop.Stops => "Stops without it", Stop.HasToBeUp => "Has to be up at the right hour", _ => "Goes on without it" };
}

public static class WhatHangs
{
    public const string PiuGame = "piugame";
    private const string PiuGamePhoenix = "piugame-phoenix";
    private const string AmPass = "am-pass";
    private const string PiuCenter = "piu-center";
    private const string TheirDiscord = "discord";
    private const string Translator = "translator";

    public const string ToolServers = "tool-servers";

    public static readonly IReadOnlyList<OutsideServer> Servers =
    [
        new(PiuGame, "PIUGAME", true, "Imports, the PIUGAME sign-in and the official boards all read from it.", RemoteServer.PiuGame),
        new(PiuGamePhoenix, "PIUGAME, Phoenix", true, "The old game’s site. The arcade game is offline, so it often fails.", RemoteServer.PiuGamePhoenix),
        new(AmPass, "AM.PASS", true, "An import signs in to PIUGAME through it.", RemoteServer.AmPass),
        new(PiuCenter, "PIU Center", true, "Chart analysis comes from it, once a week."),
        new(ToolServers, "The tools’ servers", false, "Where scores and sessions are sent at each import."),
        new(TheirDiscord, "Discord", false, "Session cards, title roles, announcements, and one of the ways to sign in.", RemoteServer.Discord),
        new(Translator, "The translator", false, "The language model that translates comments.")
    ];

    public static readonly IReadOnlyList<Hangs> All =
    [
        new(PiuGame, "Imports", Stop.Stops, "Nobody can import, or sign in with PIUGAME"),
        new(PiuGame, "Boards", Stop.HasToBeUp, now => $"Reads the boards {Eastern.Soon(AdminParts.Boards.JobOf(AdminParts.ReadsTheBoards)!.Schedule.NextAfter(now), now)}"),
        new(PiuGamePhoenix, "Imports", Stop.GoesOn, "No Phoenix imports. The other mixes go on"),
        new(AmPass, "Imports", Stop.Stops, "Nobody can sign in to import"),
        new(PiuCenter, "Charts", Stop.GoesOn, "No new chart analysis. What’s here stays"),
        new("Imports", "Ratings", Stop.GoesOn, "Only typed scores move a rating"),
        new("Imports", "TierLists", Stop.GoesOn, "Built from the scores already here"),
        new("Imports", "Events", Stop.GoesOn, "Weekly boards get no imported scores"),
        new("Imports", "Tools", Stop.GoesOn, "Nothing to send them"),
        new("Imports", "Discord", Stop.GoesOn, "No session cards to post"),
        new("Boards", "TierLists", Stop.GoesOn, "Hardmode keeps last week’s picks"),
        new("Charts", "TierLists", Stop.Stops, "A chart it doesn’t know crashes a list"),
        new("Charts", "Events", Stop.GoesOn, "Draws only from the charts it has"),
        new("Events", "Discord", Stop.GoesOn, "No draw to announce"),
        new(ToolServers, "Tools", Stop.HasToBeUp, "A tool that’s down misses what it’s sent"),
        new(TheirDiscord, "Discord", Stop.Stops, "No cards, no roles, no Discord sign-in"),
        new(Translator, "Players", Stop.GoesOn, "New comments stay untranslated")
    ];

    public static OutsideServer? Server(string? id) => Servers.FirstOrDefault(server => server.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public static IReadOnlyList<Hangs> TakenBy(string server)
    {
        var first = All.Where(each => each.From == server).ToArray();
        var next = first.Where(each => each.How != Stop.HasToBeUp).SelectMany(each => All.Where(other => other.From == each.To))
            .Where(each => first.All(other => other.To != each.To)).DistinctBy(each => each.To).Select(each => each with { How = Stop.GoesOn });
        return [..first, ..next];
    }
}
