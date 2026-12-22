using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles.Rise;

public sealed class RiseTitleList : IPhoenixTitleList
{
    private const string Stages = """
        RUN & STAIR S
        Pumpnia: Final Approach S13
        Elysian Steps S14
        Starlight Serenade S15
        Synergy Overdrive S16
        Signal Collapse S17
        The End of Halcyon S18
        Galactic Terminus S19
        Shockwave S19
        Echoes of 1950 S20
        Requiem for Versailles S20
        Trial by Fire S21
        Clash with Bastet S22
        Physalis Descent S22
        Midnight Sonata S23
        Gamma Spectrum S24

        DRILL & JACK S
        Guitar Reverie S13
        Dreamfall S15
        Rotary Signal S16
        The Demon's Pursuit S17
        Last Light in the Royal Tomb S17
        Giselle's Passacaglia S18
        Halloween 1948 S19
        Rise of the Kraken S19
        Astral Trace S19
        High Stakes S20
        Ring of Fire S21
        Ballet in Stone S22
        Sweet Refuge S23
        Abyssal Archive: 1948 S24
        Aragami's Puppet Theater S25

        BRACKET & JUMP S
        Supernova Gambit S14
        My Own Rhythm S15
        Supernova Dance S16
        Song of the Flower Field S17
        Divine Domain S18
        Rebirth in A S19
        Stellar Turn S19
        Echo at the Terminus S20
        Alice's Showdown S20
        Eris Serenade S22
        Entrance to the Abyss S22
        Bass Transmission S23
        Star in the Void S23
        Four Lights on the Frontier S25
        Severed Strings S25

        LONGNOTE S
        Siege of the Moon Palace S14
        Crossed Hearts S15
        Clash in the Flower Field S16
        Dance Euphoria S16
        Sudden Exposure S17
        Twilight Waltz S18
        Physalis: Last Stand S19
        Piano Afterimage S19
        Coordinates 8,6 S20
        Step Zero S20
        Spade Signal S21
        Origin of Color S22
        Yellow Marker S23
        Stakes of the Spade S23
        Gamma Dynamo S24

        MIX S
        Release S13
        April Showdown S14
        Signal Behind the Scenes S16
        Endless Universe S17
        Final Target S17
        Roar of the Unseen Dragon S18
        Galactic Imperial March S19
        God of the Deep S20
        Last Hand at Versailles S20
        Megahertz Duel S21
        Morrigan's Abyss S22
        Adrift in Space S23
        Before the Supernova S23
        Four Lights S25
        Return to 1948 S26

        RUN & STAIR HD
        Alice's Waypoint HD14
        Fading Night HD16
        The Burning Abyss HD18
        Gamma Allegro HD19
        Carmen's Route HD20
        Return of Aragami HD21
        Red Snow Reverie HD22
        Illusions of Growth HD23
        Physalis Pursuit HD25
        Godchaser HD26

        DRILL & JACK HD
        Watchers of the Moon Palace HD14
        Final Transmission HD16
        Pursuit at the Royal Tomb HD18
        Giselle in a Trance HD19
        Hestia's Lucid Dream HD20
        Dance of Fortune HD21
        Morrigan's Sonata HD23
        Physalis Imperium HD23
        Eldritch Frontier HD25
        Puppet Myth HD26

        BRACKET & JUMP HD
        Frequency of Misfortune HD15
        Stellar Pirouette HD17
        Euphoria Encore HD18
        Flower Field Hypnosis HD19
        Morrigan's Heart HD20
        Moment of Release HD22
        Nocturne in Roxia HD23
        Laplace Apparition HD23
        Supernova Phalanx HD25
        Reborn in A HD26

        LONGNOTE HD
        Baroque Halloween HD14
        April Paradise HD16
        Altale in Bloom HD17
        Divine Serenade HD19
        Physalis Dissonance HD20
        8-6 Gambit HD21
        Scarlet Transmission HD22
        Mythic Frequency HD23
        Stakes of the Spade HD24
        Origin of Gamma HD26

        MIX HD
        Heart of April HD15
        After the Apocalypse HD17
        The Final Wager HD18
        The Roxian Deep HD19
        Ball at Versailles HD20
        Galactic Dance Suite HD21
        Galactic Audition 1950 HD22
        Fall of Versailles HD23
        Pulse of Aragami HD26
        Curtain Fall: 1948 HD28
        """;

    private static readonly IReadOnlyList<PhoenixTitle> Rungs = Stages.ReplaceLineEndings("\n").Split("\n\n")
        .SelectMany(track => Track(track.Split('\n')))
        .ToArray();

    private static readonly IReadOnlyList<PhoenixTitle> SkillTitles = Rungs
        .Append(new Phoenix2TitleSetTitle("SPECIALIST", "Earn all skill titles", "Misc.",
            Rungs.Select(t => t.Category).Distinct(), Rungs.OfType<RiseSkillTitle>().Count()))
        .ToArray();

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

    public static IEnumerable<PhoenixTitle> TrackTitles => Rungs;

    private static IEnumerable<PhoenixTitle> Track(string[] lines)
    {
        Name track = lines[0];
        var stages = lines[1..];
        for (var i = 0; i < stages.Length; i++)
        {
            var split = stages[i].LastIndexOf(' ');
            var (type, level) = DifficultyLevel.ParseShortHand(stages[i][(split + 1)..]);
            yield return new RiseSkillTitle($"[{track}] LV.{i + 1}", track, stages[i][..split], type, level);
        }

        yield return new Phoenix2TitleSetTitle($"[{track}] EXPERT", $"[{track}] Earn {stages.Length} Titles", track,
            new[] { track }, stages.Length);
    }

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
