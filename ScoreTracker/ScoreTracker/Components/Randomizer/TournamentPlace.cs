using Microsoft.AspNetCore.WebUtilities;

namespace ScoreTracker.Web.Components.Randomizer;

public enum TournamentView
{
    Matches,
    Marking,
    Drawing
}

public sealed record TournamentPlace(Guid Tournament, Guid? Match = null, TournamentView View = TournamentView.Matches)
{
    private const string On = "on";
    private const string Marks = "match";
    private const string Draws = "draw";

    public string Address => $"/Tournament/{Tournament}{(Match is { } match ? $"/Match/{match}" : "")}" + View switch
    {
        TournamentView.Marking => $"?{On}={Marks}",
        TournamentView.Drawing => $"?{On}={Draws}",
        _ => ""
    };

    public TournamentPlace WithItsMatches => this with { View = TournamentView.Matches };

    public static TournamentPlace Read(Guid tournament, Uri address)
    {
        var on = QueryHelpers.ParseQuery(address.Query).TryGetValue(On, out var asked) ? asked.ToString() : null;
        return new TournamentPlace(tournament, Guid.TryParse(address.Segments[^1].TrimEnd('/'), out var last) && last != tournament ? last : null,
            on switch { Marks => TournamentView.Marking, Draws => TournamentView.Drawing, _ => TournamentView.Matches });
    }
}
