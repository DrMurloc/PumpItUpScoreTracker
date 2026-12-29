using Microsoft.AspNetCore.WebUtilities;

namespace ScoreTracker.Web.Components.Randomizer;

public enum TournamentView
{
    Matches,
    Marking,
    Drawing,
    Setting
}

public sealed record TournamentPlace(Guid Tournament, Guid? Match = null, TournamentView View = TournamentView.Matches)
{
    private const string On = "on";
    private const string Marks = "match";
    private const string Draws = "draw";
    private const string Sets = "preset";

    public string? Preset { get; private init; }

    public string Address => $"/Tournament/{Tournament}{(Match is { } match ? $"/Match/{match}" : "")}" + View switch
    {
        TournamentView.Marking => $"?{On}={Marks}",
        TournamentView.Drawing => $"?{On}={Draws}",
        TournamentView.Setting => $"?{Sets}={Uri.EscapeDataString(Preset!)}",
        _ => ""
    };

    public TournamentPlace WithItsMatches => new(Tournament, Match);

    public TournamentPlace ToSet(string preset) => new(Tournament, View: TournamentView.Setting) { Preset = preset };

    public static TournamentPlace Read(Guid tournament, Uri address)
    {
        var asked = QueryHelpers.ParseQuery(address.Query);
        if (asked.TryGetValue(Sets, out var preset) && !string.IsNullOrWhiteSpace(preset)) return new TournamentPlace(tournament).ToSet(preset.ToString());
        var on = asked.TryGetValue(On, out var what) ? what.ToString() : null;
        return new TournamentPlace(tournament, Guid.TryParse(address.Segments[^1].TrimEnd('/'), out var last) && last != tournament ? last : null,
            on switch { Marks => TournamentView.Marking, Draws => TournamentView.Drawing, _ => TournamentView.Matches });
    }
}
