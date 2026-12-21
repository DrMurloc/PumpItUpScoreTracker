using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles.Rise;

public sealed class RiseTitleList : IPhoenixTitleList
{
    private static readonly Name[] Tracks =
    {
        "RUN & STAIR S",
        "DRILL & JACK S",
        "BRACKET & JUMP S",
        "LONGNOTE S",
        "MIX S",
        "RUN & STAIR HD",
        "DRILL & JACK HD",
        "BRACKET & JUMP HD",
        "LONGNOTE HD",
        "MIX HD"
    };

    private static readonly PhoenixTitle[] SkillTitles =
    {
        new RiseSkillTitle("[RUN & STAIR S] LV.1", "RUN & STAIR S", "Pumpnia: Final Approach", ChartType.Single, 13),
        new RiseSkillTitle("[RUN & STAIR S] LV.2", "RUN & STAIR S", "Elysian Steps", ChartType.Single, 14),
        new RiseSkillTitle("[RUN & STAIR S] LV.3", "RUN & STAIR S", "Starlight Serenade", ChartType.Single, 15),
        new RiseSkillTitle("[RUN & STAIR S] LV.4", "RUN & STAIR S", "Synergy Overdrive", ChartType.Single, 16),
        new RiseSkillTitle("[RUN & STAIR S] LV.5", "RUN & STAIR S", "Signal Collapse", ChartType.Single, 17),
        new RiseSkillTitle("[RUN & STAIR S] LV.6", "RUN & STAIR S", "The End of Halcyon", ChartType.Single, 18),
        new RiseSkillTitle("[RUN & STAIR S] LV.7", "RUN & STAIR S", "Galactic Terminus", ChartType.Single, 19),
        new RiseSkillTitle("[RUN & STAIR S] LV.8", "RUN & STAIR S", "Shockwave", ChartType.Single, 19),
        new RiseSkillTitle("[RUN & STAIR S] LV.9", "RUN & STAIR S", "Echoes of 1950", ChartType.Single, 20),
        new RiseSkillTitle("[RUN & STAIR S] LV.10", "RUN & STAIR S", "Requiem for Versailles", ChartType.Single, 20),
        new RiseSkillTitle("[RUN & STAIR S] LV.11", "RUN & STAIR S", "Trial by Fire", ChartType.Single, 21),
        new RiseSkillTitle("[RUN & STAIR S] LV.12", "RUN & STAIR S", "Clash with Bastet", ChartType.Single, 22),
        new RiseSkillTitle("[RUN & STAIR S] LV.13", "RUN & STAIR S", "Physalis Descent", ChartType.Single, 22),
        new RiseSkillTitle("[RUN & STAIR S] LV.14", "RUN & STAIR S", "Midnight Sonata", ChartType.Single, 23),
        new RiseSkillTitle("[RUN & STAIR S] LV.15", "RUN & STAIR S", "Gamma Spectrum", ChartType.Single, 24),
        new Phoenix2TitleSetTitle("[RUN & STAIR S] EXPERT", "[RUN & STAIR S] Earn 15 Titles", "RUN & STAIR S", new Name[] { "RUN & STAIR S" }, 15),
        new RiseSkillTitle("[DRILL & JACK S] LV.1", "DRILL & JACK S", "Guitar Reverie", ChartType.Single, 13),
        new RiseSkillTitle("[DRILL & JACK S] LV.2", "DRILL & JACK S", "Dreamfall", ChartType.Single, 15),
        new RiseSkillTitle("[DRILL & JACK S] LV.3", "DRILL & JACK S", "Rotary Signal", ChartType.Single, 16),
        new RiseSkillTitle("[DRILL & JACK S] LV.4", "DRILL & JACK S", "The Demon's Pursuit", ChartType.Single, 17),
        new RiseSkillTitle("[DRILL & JACK S] LV.5", "DRILL & JACK S", "Last Light in the Royal Tomb", ChartType.Single, 17),
        new RiseSkillTitle("[DRILL & JACK S] LV.6", "DRILL & JACK S", "Giselle's Passacaglia", ChartType.Single, 18),
        new RiseSkillTitle("[DRILL & JACK S] LV.7", "DRILL & JACK S", "Halloween 1948", ChartType.Single, 19),
        new RiseSkillTitle("[DRILL & JACK S] LV.8", "DRILL & JACK S", "Rise of the Kraken", ChartType.Single, 19),
        new RiseSkillTitle("[DRILL & JACK S] LV.9", "DRILL & JACK S", "Astral Trace", ChartType.Single, 19),
        new RiseSkillTitle("[DRILL & JACK S] LV.10", "DRILL & JACK S", "High Stakes", ChartType.Single, 20),
        new RiseSkillTitle("[DRILL & JACK S] LV.11", "DRILL & JACK S", "Ring of Fire", ChartType.Single, 21),
        new RiseSkillTitle("[DRILL & JACK S] LV.12", "DRILL & JACK S", "Ballet in Stone", ChartType.Single, 22),
        new RiseSkillTitle("[DRILL & JACK S] LV.13", "DRILL & JACK S", "Sweet Refuge", ChartType.Single, 23),
        new RiseSkillTitle("[DRILL & JACK S] LV.14", "DRILL & JACK S", "Abyssal Archive: 1948", ChartType.Single, 24),
        new RiseSkillTitle("[DRILL & JACK S] LV.15", "DRILL & JACK S", "Aragami's Puppet Theater", ChartType.Single, 25),
        new Phoenix2TitleSetTitle("[DRILL & JACK S] EXPERT", "[DRILL & JACK S] Earn 15 Titles", "DRILL & JACK S", new Name[] { "DRILL & JACK S" }, 15),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.1", "BRACKET & JUMP S", "Supernova Gambit", ChartType.Single, 14),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.2", "BRACKET & JUMP S", "My Own Rhythm", ChartType.Single, 15),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.3", "BRACKET & JUMP S", "Supernova Dance", ChartType.Single, 16),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.4", "BRACKET & JUMP S", "Song of the Flower Field", ChartType.Single, 17),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.5", "BRACKET & JUMP S", "Divine Domain", ChartType.Single, 18),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.6", "BRACKET & JUMP S", "Rebirth in A", ChartType.Single, 19),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.7", "BRACKET & JUMP S", "Stellar Turn", ChartType.Single, 19),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.8", "BRACKET & JUMP S", "Echo at the Terminus", ChartType.Single, 20),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.9", "BRACKET & JUMP S", "Alice's Showdown", ChartType.Single, 20),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.10", "BRACKET & JUMP S", "Eris Serenade", ChartType.Single, 22),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.11", "BRACKET & JUMP S", "Entrance to the Abyss", ChartType.Single, 22),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.12", "BRACKET & JUMP S", "Bass Transmission", ChartType.Single, 23),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.13", "BRACKET & JUMP S", "Star in the Void", ChartType.Single, 23),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.14", "BRACKET & JUMP S", "Four Lights on the Frontier", ChartType.Single, 25),
        new RiseSkillTitle("[BRACKET & JUMP S] LV.15", "BRACKET & JUMP S", "Severed Strings", ChartType.Single, 25),
        new Phoenix2TitleSetTitle("[BRACKET & JUMP S] EXPERT", "[BRACKET & JUMP S] Earn 15 Titles", "BRACKET & JUMP S", new Name[] { "BRACKET & JUMP S" }, 15),
        new RiseSkillTitle("[LONGNOTE S] LV.1", "LONGNOTE S", "Siege of the Moon Palace", ChartType.Single, 14),
        new RiseSkillTitle("[LONGNOTE S] LV.2", "LONGNOTE S", "Crossed Hearts", ChartType.Single, 15),
        new RiseSkillTitle("[LONGNOTE S] LV.3", "LONGNOTE S", "Clash in the Flower Field", ChartType.Single, 16),
        new RiseSkillTitle("[LONGNOTE S] LV.4", "LONGNOTE S", "Dance Euphoria", ChartType.Single, 16),
        new RiseSkillTitle("[LONGNOTE S] LV.5", "LONGNOTE S", "Sudden Exposure", ChartType.Single, 17),
        new RiseSkillTitle("[LONGNOTE S] LV.6", "LONGNOTE S", "Twilight Waltz", ChartType.Single, 18),
        new RiseSkillTitle("[LONGNOTE S] LV.7", "LONGNOTE S", "Physalis: Last Stand", ChartType.Single, 19),
        new RiseSkillTitle("[LONGNOTE S] LV.8", "LONGNOTE S", "Piano Afterimage", ChartType.Single, 19),
        new RiseSkillTitle("[LONGNOTE S] LV.9", "LONGNOTE S", "Coordinates 8,6", ChartType.Single, 20),
        new RiseSkillTitle("[LONGNOTE S] LV.10", "LONGNOTE S", "Step Zero", ChartType.Single, 20),
        new RiseSkillTitle("[LONGNOTE S] LV.11", "LONGNOTE S", "Spade Signal", ChartType.Single, 21),
        new RiseSkillTitle("[LONGNOTE S] LV.12", "LONGNOTE S", "Origin of Color", ChartType.Single, 22),
        new RiseSkillTitle("[LONGNOTE S] LV.13", "LONGNOTE S", "Yellow Marker", ChartType.Single, 23),
        new RiseSkillTitle("[LONGNOTE S] LV.14", "LONGNOTE S", "Stakes of the Spade", ChartType.Single, 23),
        new RiseSkillTitle("[LONGNOTE S] LV.15", "LONGNOTE S", "Gamma Dynamo", ChartType.Single, 24),
        new Phoenix2TitleSetTitle("[LONGNOTE S] EXPERT", "[LONGNOTE S] Earn 15 Titles", "LONGNOTE S", new Name[] { "LONGNOTE S" }, 15),
        new RiseSkillTitle("[MIX S] LV.1", "MIX S", "Release", ChartType.Single, 13),
        new RiseSkillTitle("[MIX S] LV.2", "MIX S", "April Showdown", ChartType.Single, 14),
        new RiseSkillTitle("[MIX S] LV.3", "MIX S", "Signal Behind the Scenes", ChartType.Single, 16),
        new RiseSkillTitle("[MIX S] LV.4", "MIX S", "Endless Universe", ChartType.Single, 17),
        new RiseSkillTitle("[MIX S] LV.5", "MIX S", "Final Target", ChartType.Single, 17),
        new RiseSkillTitle("[MIX S] LV.6", "MIX S", "Roar of the Unseen Dragon", ChartType.Single, 18),
        new RiseSkillTitle("[MIX S] LV.7", "MIX S", "Galactic Imperial March", ChartType.Single, 19),
        new RiseSkillTitle("[MIX S] LV.8", "MIX S", "God of the Deep", ChartType.Single, 20),
        new RiseSkillTitle("[MIX S] LV.9", "MIX S", "Last Hand at Versailles", ChartType.Single, 20),
        new RiseSkillTitle("[MIX S] LV.10", "MIX S", "Megahertz Duel", ChartType.Single, 21),
        new RiseSkillTitle("[MIX S] LV.11", "MIX S", "Morrigan's Abyss", ChartType.Single, 22),
        new RiseSkillTitle("[MIX S] LV.12", "MIX S", "Adrift in Space", ChartType.Single, 23),
        new RiseSkillTitle("[MIX S] LV.13", "MIX S", "Before the Supernova", ChartType.Single, 23),
        new RiseSkillTitle("[MIX S] LV.14", "MIX S", "Four Lights", ChartType.Single, 25),
        new RiseSkillTitle("[MIX S] LV.15", "MIX S", "Return to 1948", ChartType.Single, 26),
        new Phoenix2TitleSetTitle("[MIX S] EXPERT", "[MIX S] Earn 15 Titles", "MIX S", new Name[] { "MIX S" }, 15),
        new RiseSkillTitle("[RUN & STAIR HD] LV.1", "RUN & STAIR HD", "Alice's Waypoint", ChartType.HalfDouble, 14),
        new RiseSkillTitle("[RUN & STAIR HD] LV.2", "RUN & STAIR HD", "Fading Night", ChartType.HalfDouble, 16),
        new RiseSkillTitle("[RUN & STAIR HD] LV.3", "RUN & STAIR HD", "The Burning Abyss", ChartType.HalfDouble, 18),
        new RiseSkillTitle("[RUN & STAIR HD] LV.4", "RUN & STAIR HD", "Gamma Allegro", ChartType.HalfDouble, 19),
        new RiseSkillTitle("[RUN & STAIR HD] LV.5", "RUN & STAIR HD", "Carmen's Route", ChartType.HalfDouble, 20),
        new RiseSkillTitle("[RUN & STAIR HD] LV.6", "RUN & STAIR HD", "Return of Aragami", ChartType.HalfDouble, 21),
        new RiseSkillTitle("[RUN & STAIR HD] LV.7", "RUN & STAIR HD", "Red Snow Reverie", ChartType.HalfDouble, 22),
        new RiseSkillTitle("[RUN & STAIR HD] LV.8", "RUN & STAIR HD", "Illusions of Growth", ChartType.HalfDouble, 23),
        new RiseSkillTitle("[RUN & STAIR HD] LV.9", "RUN & STAIR HD", "Physalis Pursuit", ChartType.HalfDouble, 25),
        new RiseSkillTitle("[RUN & STAIR HD] LV.10", "RUN & STAIR HD", "Godchaser", ChartType.HalfDouble, 26),
        new Phoenix2TitleSetTitle("[RUN & STAIR HD] EXPERT", "[RUN & STAIR HD] Earn 10 Titles", "RUN & STAIR HD", new Name[] { "RUN & STAIR HD" }, 10),
        new RiseSkillTitle("[DRILL & JACK HD] LV.1", "DRILL & JACK HD", "Watchers of the Moon Palace", ChartType.HalfDouble, 14),
        new RiseSkillTitle("[DRILL & JACK HD] LV.2", "DRILL & JACK HD", "Final Transmission", ChartType.HalfDouble, 16),
        new RiseSkillTitle("[DRILL & JACK HD] LV.3", "DRILL & JACK HD", "Pursuit at the Royal Tomb", ChartType.HalfDouble, 18),
        new RiseSkillTitle("[DRILL & JACK HD] LV.4", "DRILL & JACK HD", "Giselle in a Trance", ChartType.HalfDouble, 19),
        new RiseSkillTitle("[DRILL & JACK HD] LV.5", "DRILL & JACK HD", "Hestia's Lucid Dream", ChartType.HalfDouble, 20),
        new RiseSkillTitle("[DRILL & JACK HD] LV.6", "DRILL & JACK HD", "Dance of Fortune", ChartType.HalfDouble, 21),
        new RiseSkillTitle("[DRILL & JACK HD] LV.7", "DRILL & JACK HD", "Morrigan's Sonata", ChartType.HalfDouble, 23),
        new RiseSkillTitle("[DRILL & JACK HD] LV.8", "DRILL & JACK HD", "Physalis Imperium", ChartType.HalfDouble, 23),
        new RiseSkillTitle("[DRILL & JACK HD] LV.9", "DRILL & JACK HD", "Eldritch Frontier", ChartType.HalfDouble, 25),
        new RiseSkillTitle("[DRILL & JACK HD] LV.10", "DRILL & JACK HD", "Puppet Myth", ChartType.HalfDouble, 26),
        new Phoenix2TitleSetTitle("[DRILL & JACK HD] EXPERT", "[DRILL & JACK HD] Earn 10 Titles", "DRILL & JACK HD", new Name[] { "DRILL & JACK HD" }, 10),
        new RiseSkillTitle("[BRACKET & JUMP HD] LV.1", "BRACKET & JUMP HD", "Frequency of Misfortune", ChartType.HalfDouble, 15),
        new RiseSkillTitle("[BRACKET & JUMP HD] LV.2", "BRACKET & JUMP HD", "Stellar Pirouette", ChartType.HalfDouble, 17),
        new RiseSkillTitle("[BRACKET & JUMP HD] LV.3", "BRACKET & JUMP HD", "Euphoria Encore", ChartType.HalfDouble, 18),
        new RiseSkillTitle("[BRACKET & JUMP HD] LV.4", "BRACKET & JUMP HD", "Flower Field Hypnosis", ChartType.HalfDouble, 19),
        new RiseSkillTitle("[BRACKET & JUMP HD] LV.5", "BRACKET & JUMP HD", "Morrigan's Heart", ChartType.HalfDouble, 20),
        new RiseSkillTitle("[BRACKET & JUMP HD] LV.6", "BRACKET & JUMP HD", "Moment of Release", ChartType.HalfDouble, 22),
        new RiseSkillTitle("[BRACKET & JUMP HD] LV.7", "BRACKET & JUMP HD", "Nocturne in Roxia", ChartType.HalfDouble, 23),
        new RiseSkillTitle("[BRACKET & JUMP HD] LV.8", "BRACKET & JUMP HD", "Laplace Apparition", ChartType.HalfDouble, 23),
        new RiseSkillTitle("[BRACKET & JUMP HD] LV.9", "BRACKET & JUMP HD", "Supernova Phalanx", ChartType.HalfDouble, 25),
        new RiseSkillTitle("[BRACKET & JUMP HD] LV.10", "BRACKET & JUMP HD", "Reborn in A", ChartType.HalfDouble, 26),
        new Phoenix2TitleSetTitle("[BRACKET & JUMP HD] EXPERT", "[BRACKET & JUMP HD] Earn 10 Titles", "BRACKET & JUMP HD", new Name[] { "BRACKET & JUMP HD" }, 10),
        new RiseSkillTitle("[LONGNOTE HD] LV.1", "LONGNOTE HD", "Baroque Halloween", ChartType.HalfDouble, 14),
        new RiseSkillTitle("[LONGNOTE HD] LV.2", "LONGNOTE HD", "April Paradise", ChartType.HalfDouble, 16),
        new RiseSkillTitle("[LONGNOTE HD] LV.3", "LONGNOTE HD", "Altale in Bloom", ChartType.HalfDouble, 17),
        new RiseSkillTitle("[LONGNOTE HD] LV.4", "LONGNOTE HD", "Divine Serenade", ChartType.HalfDouble, 19),
        new RiseSkillTitle("[LONGNOTE HD] LV.5", "LONGNOTE HD", "Physalis Dissonance", ChartType.HalfDouble, 20),
        new RiseSkillTitle("[LONGNOTE HD] LV.6", "LONGNOTE HD", "8-6 Gambit", ChartType.HalfDouble, 21),
        new RiseSkillTitle("[LONGNOTE HD] LV.7", "LONGNOTE HD", "Scarlet Transmission", ChartType.HalfDouble, 22),
        new RiseSkillTitle("[LONGNOTE HD] LV.8", "LONGNOTE HD", "Mythic Frequency", ChartType.HalfDouble, 23),
        new RiseSkillTitle("[LONGNOTE HD] LV.9", "LONGNOTE HD", "Stakes of the Spade", ChartType.HalfDouble, 24),
        new RiseSkillTitle("[LONGNOTE HD] LV.10", "LONGNOTE HD", "Origin of Gamma", ChartType.HalfDouble, 26),
        new Phoenix2TitleSetTitle("[LONGNOTE HD] EXPERT", "[LONGNOTE HD] Earn 10 Titles", "LONGNOTE HD", new Name[] { "LONGNOTE HD" }, 10),
        new RiseSkillTitle("[MIX HD] LV.1", "MIX HD", "Heart of April", ChartType.HalfDouble, 15),
        new RiseSkillTitle("[MIX HD] LV.2", "MIX HD", "After the Apocalypse", ChartType.HalfDouble, 17),
        new RiseSkillTitle("[MIX HD] LV.3", "MIX HD", "The Final Wager", ChartType.HalfDouble, 18),
        new RiseSkillTitle("[MIX HD] LV.4", "MIX HD", "The Roxian Deep", ChartType.HalfDouble, 19),
        new RiseSkillTitle("[MIX HD] LV.5", "MIX HD", "Ball at Versailles", ChartType.HalfDouble, 20),
        new RiseSkillTitle("[MIX HD] LV.6", "MIX HD", "Galactic Dance Suite", ChartType.HalfDouble, 21),
        new RiseSkillTitle("[MIX HD] LV.7", "MIX HD", "Galactic Audition 1950", ChartType.HalfDouble, 22),
        new RiseSkillTitle("[MIX HD] LV.8", "MIX HD", "Fall of Versailles", ChartType.HalfDouble, 23),
        new RiseSkillTitle("[MIX HD] LV.9", "MIX HD", "Pulse of Aragami", ChartType.HalfDouble, 26),
        new RiseSkillTitle("[MIX HD] LV.10", "MIX HD", "Curtain Fall: 1948", ChartType.HalfDouble, 28),
        new Phoenix2TitleSetTitle("[MIX HD] EXPERT", "[MIX HD] Earn 10 Titles", "MIX HD", new Name[] { "MIX HD" }, 10),

        new Phoenix2TitleSetTitle("SPECIALIST", "Earn all skill titles", "Misc.", Tracks, 125)
    };

    private readonly PumbilityLadderTitleList _ladders = new(MixEnum.Rise);
    private readonly IReadOnlyDictionary<Name, PhoenixTitle> _lookup;

    static RiseTitleList()
    {
        TitleHelpers.Rail(TrackTitles, t => (Name?)t.Category);
    }

    public RiseTitleList()
    {
        _lookup = BuildList().ToDictionary(t => t.Name);
    }

    public static IEnumerable<PhoenixTitle> TrackTitles => SkillTitles.Where(t => Tracks.Contains(t.Category));

    public IEnumerable<PhoenixTitle> BuildList()
    {
        return _ladders.BuildList().Concat(SkillTitles);
    }

    public PhoenixTitle GetTitleByName(Name name)
    {
        return _lookup[name];
    }

    public IEnumerable<PhoenixTitleProgress> BuildProgress(IDictionary<Guid, Chart> charts,
        IEnumerable<RecordedPhoenixScore> attempts, ISet<Name> completedTitles)
    {
        var scores = attempts.ToArray();
        var skills = SkillTitles.Select(t => new PhoenixTitleProgress(t)).ToArray();
        foreach (var attempt in scores.Where(a => charts.TryGetValue(a.ChartId, out var chart) && chart.IsGhost))
        foreach (var title in skills)
            title.ApplyAttempt(charts[attempt.ChartId], attempt);

        foreach (var title in skills)
            if (completedTitles.Contains(title.Title.Name))
                title.Complete();

        foreach (var title in skills)
            if (title.PhoenixTitle is Phoenix2TitleSetTitle set)
                title.ApplyDirectProgress(skills.Count(p => set.CountsMember(p.PhoenixTitle) && p.IsComplete));

        return _ladders.BuildProgress(charts, scores, completedTitles).Concat(skills).ToArray();
    }
}
