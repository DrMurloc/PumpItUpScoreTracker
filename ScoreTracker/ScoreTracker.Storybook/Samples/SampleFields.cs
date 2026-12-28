using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public sealed record SampleField(string Name, string Sample, string Label, string Holds, string Group, int Lacking, string Example, string Kind, params string[] Also);

public sealed record SampleSkill(string Name, string Says, int Charts, int BesideTwists, int BesideTwistsAndRuns, int At20To22);

public static class SampleFields
{
    public const string Numbers = "numbers";
    public const string Names = "names";
    public const string Choices = "choices";
    public const string Several = "several";
    public const string YesNo = "yes or no";

    public static readonly IReadOnlyList<SampleField> All =
    [
        new("level", "S20", "Level", "The number on its bubble. S20 is Singles only, 20 is either side", "Chart", 0, "Bee has S7, S10, S12, S17, S19, D15, D20, D23, D24", Numbers, "difficulty", "folder"),
        new("type", "'Single'", "Type", "Single, Double or Co-op", "Chart", 0, "Bee S17: Single", Choices, "side", "mode"),
        new("skill", "'Twists'", "Skill", "What the steps ask of you. A chart has up to three", "Chart", 503, "Bee S17: Hands, Drills, Twists", Several, "badge", "tech", "pattern"),
        new("noteCount", "1200", "Note count", "How many notes it has", "Chart", 68, "Bee S17: 830", Numbers, "steps", "arrows"),
        new("nps", "12.5", "Notes per second", "How dense it is", "Chart", 503, "Bee S17: 9.8", Numbers, "density", "stamina"),
        new("version", "'1.02.0'", "Added in", "The update that brought it to this mix", "Chart", 0, "Bee S17: 1.00.0", Numbers, "patch", "update", "release"),
        new("debut", "true", "New in this mix", "It came out in this mix", "Chart", 0, "Bee S17: no", YesNo, "new"),
        new("song", "'Good Night'", "Song", "Its name, or a piece of it", "Song", 0, "Bee S17: Bee", Names, "title", "music"),
        new("artist", "'BanYa'", "Artist", "Who made the song", "Song", 39, "Bee S17: BanYa", Names, "band", "composer"),
        new("songType", "'Remix'", "Song type", "Arcade, Short Cut, Full Song or Remix", "Song", 0, "Bee S17: Arcade", Choices, "cut"),
        new("channel", "'K-Pop'", "Channel", "Where the song sits on the machine", "Song", 0, "Bee S17: Original", Choices, "genre"),
        new("bpm", "180", "BPM", "Every speed the song reaches", "Song", 37, "Bee S17: 160", Numbers, "speed", "tempo", "fast", "slow"),
        new("slowestBpm", "90", "Slowest BPM", "Its slowest part", "Song", 37, "Bee S17: 160", Numbers, "speed"),
        new("fastestBpm", "200", "Fastest BPM", "Its fastest part", "Song", 37, "Bee S17: 160", Numbers, "speed"),
        new("bpmChanges", "false", "Speed changes", "The song gets faster or slower on the way", "Song", 37, "Bee S17: no", YesNo, "gimmick"),
        new("duration", "2:10", "Length", "How long the song runs", "Song", 0, "Bee S17: 1:28", Numbers, "time", "minutes"),
        new("passDifficulty", "'Hard'", "Pass difficulty", "How hard it is to pass for its level", "How hard", 968, "Bee S17: Medium", Numbers, "tier"),
        new("scoreDifficulty", "'Easy'", "Score difficulty", "How hard it is to score for its level", "How hard", 144, "Bee S17: Hard", Numbers, "tier"),
        new("scoringLevel", "21.5", "Scoring level", "How hard it is to score, as a level with a decimal", "How hard", 739, "Bee S17: 18.8", Numbers, "decimal"),
        new("passed", "false", "Passed", "You’ve passed it on this mix", "You", 0, "Bee S17: yes", YesNo, "cleared", "beaten"),
        new("played", "true", "Played", "You have a score on it, passed or not", "You", 0, "Bee S17: yes", YesNo, "tried"),
        new("grade", "'AA'", "Your grade", "Your best grade on it", "You", 1734, "Bee S17: SS", Numbers, "letter", "rank"),
        new("score", "990000", "Your score", "Your best score, up to 1,000,000", "You", 1734, "Bee S17: 980,000", Numbers, "points"),
        new("plate", "'PG'", "Your plate", "The plate on your best score", "You", 1734, "Bee S17: MG", Numbers, "combo"),
        new("savedIn", "'To Do'", "Saved in", "Your To Do list or your Favorites", "You", 4814, "Bee S17: Favorites", Several, "bookmark", "list"),
        new("countsIn", "'PUMBILITY'", "Counts in", "It’s one of the charts your PUMBILITY is made of", "You", 4890, "Bee S17: PUMBILITY", Several, "top50", "best"),
        new("recordedDays", "30", "Days since your best", "How long ago you set your best score", "You", 1172, "Bee S17: 7", Numbers, "ago", "recent")
    ];

    public static readonly IReadOnlyList<SampleField> First = new[] { "level", "passed", "songType", "grade", "skill", "bpm", "song", "version", "channel", "savedIn" }.Select(name => All.Single(field => field.Name == name)).ToArray();

    public static readonly IReadOnlyList<SampleSkill> Skills =
    [
        new("Twists", "You turn sideways", 1386, 1386, 1896, 104), new("Bursty", "Short runs with rests between", 1223, 2350, 2751, 88), new("Runs Without Twists", "Runs facing the screen", 882, 2170, 2235, 64),
        new("Doublesteps", "One foot twice in a row", 828, 2035, 2528, 58), new("Jumps", "Both feet at once", 806, 2004, 2500, 53), new("Drills", "The same two arrows, over and over", 793, 2022, 2463, 62),
        new("Jacks", "The same arrow again and again, one foot", 791, 2010, 2499, 58), new("Anchor Runs", "Runs where one arrow keeps coming back", 767, 1962, 2351, 69), new("Runs", "Foot after foot, without a stop", 731, 1896, 1896, 48),
        new("Sustained", "Long stretches without a rest", 563, 1758, 2196, 38), new("Side-3 Singles", "Only the three arrows on one side", 531, 1738, 2226, 61), new("Bracket Jumps", "Three or four arrows at once", 447, 1771, 2274, 50),
        new("Brackets", "Two arrows under one foot", 434, 1778, 2281, 54), new("5-Stairs", "A run across one pad", 368, 1564, 2046, 72), new("Bracket Twists", "Brackets while you turn", 301, 1633, 2141, 59),
        new("Mid-4 Doubles", "Only the four arrows in the middle", 300, 1600, 2104, 0), new("Footswitches", "The same arrow, the other foot", 290, 1566, 2070, 36), new("Bracket Runs", "Runs with two arrows under one foot", 284, 1652, 2144, 71),
        new("Mid-6 Doubles", "Only the six arrows in the middle", 278, 1581, 2087, 0), new("Cross-pad Transitions", "Four steps from one pad to the other", 246, 1534, 2032, 0),
        new("Staggered Brackets", "One foot, two arrows, one just after the other", 222, 1576, 2082, 63), new("Bracket Drills", "Drills with two arrows under one foot", 203, 1574, 2081, 57),
        new("Co-op Pad Transitions", "Six steps from one edge of the two pads to the other", 202, 1514, 2012, 0), new("10-Stairs", "A run across both pads", 140, 1490, 1991, 0),
        new("Hold Footslides", "The foot on a hold presses other arrows too", 123, 1493, 2001, 33), new("Yog Walks", "A long zigzag across both pads, two arrows on and one back", 100, 1475, 1975, 0),
        new("Hands", "More arrows than two feet can take", 32, 1411, 1921, 3), new("Splits", "Your feet far apart", 28, 1409, 1919, 0), new("Hold Footswitches", "You change feet on an arrow you’re holding", 12, 1395, 1905, 2)
    ];
}
