using System.Text.RegularExpressions;
using ScoreTracker.Components;
using ScoreTracker.Storybook.Examples.Time;

namespace ScoreTracker.Storybook;

public static partial class SampleComments
{
    public const CommentRights OnYours = CommentRights.Answer | CommentRights.Edit | CommentRights.Delete;
    public const CommentRights OnAnyoneElses = CommentRights.Like | CommentRights.Answer | CommentRights.Report;
    public const CommentRights AsAModerator = OnAnyoneElses | CommentRights.Remove;
    public const CommentRights WhereYouCantPost = CommentRights.Like | CommentRights.Report;
    public const CommentRights OnANote = CommentRights.Edit | CommentRights.Delete;

    public const string Refused = "You are not a member of that community.";
    public const string NearlyFull = "I used to think this chart was about speed, and it isn’t. It’s about where your weight is when the runs change direction. Stand a little further back than feels right, keep your knees soft and let the upper arrows come to you. The drill in the middle is where you rest, believe it or not, because the bar takes the weight. What still gets me is the twist before the last run. I’ve tried it facing left, facing right and once by accident. Facing right wins, but not by much.";
    public const string TooLong = $"{NearlyFull} And I’m still not sure that’s why I passed: ask me again next year.";

    private const string Long = "What finally got me through it, in the order I learned it. Turn the speed down one step from what you’re used to. Take the bar for the worst of it and for nothing else. Breathe out on the jumps. Do the first half at eighty percent and don’t look at the combo. If your left leg goes first, you’re crossing where you don’t have to: record yourself once and count. And play it second in a set, not last. I tried it last for two months and never got past the middle.";

    public static readonly Audience Public = new("public", "Public");
    public static readonly Audience Notes = new("notes", "Notes") { IsNotes = true };
    public static readonly Audience BayAreaPump = Community("Bay Area Pump");
    public static readonly Audience SeoulSteps = Community("Seoul Steps") with { MayPost = false };

    public static readonly IReadOnlyList<Audience> Yours = [Public, Notes, BayAreaPump, Community("Friday Bracket") with { MayPost = false }];

    public static readonly IReadOnlyList<Audience> OfManyCommunities =
    [
        Public, Notes, .. new[]
        {
            "21 Club", "Bay Area Pump", "Busan Arrows", "Club de São Paulo", "Élan", "Friday Bracket", "Gimhae Friends", "Kansai Steps", "Lima Nocturna", "London Pads", "NorCal Pump", "Northern Lights", "Pump Berlin", "Pump Bogotá", "#pumplisboa", "Seoul Steps", "서울 스텝스",
            "Sunday Legs", "The Greater Northern California Pump It Up Weekend Practice", "Warm Up Crew"
        }.Select(Community)
    ];

    public static readonly IReadOnlyList<Choice<string>> Languages = [new("en", "English"), new("es", "español"), new("fr", "français"), new("ko", "한국어"), new("pt", "português")];

    public static readonly IReadOnlyList<Choice<string>> Reasons =
        new[] { "Spam or advertising", "Off topic", "Wrong information", "Hate or discrimination", "Threats or harassment", "I just want attention. Hi." }.Select(reason => new Choice<string>(reason, reason)).ToArray();

    public static readonly CommentItem Barefoot = By(SamplePlayers.Mateo, "Barefoot or shoes for the drills?", 6 * 24);
    public static readonly CommentItem Shoes = FromYou("Shoes. Always. Barefoot costs me ten perfects a run.", 3) with { Likes = 2 };
    public static readonly CommentItem TheBracketRun = By(SamplePlayers.Kaiju7, "The bracket run. I take the bar for these eight measures and let go right after.", 5 * 24) with { Likes = 7, Second = 48.25m };
    public static readonly CommentItem HardPads = By(SamplePlayers.Halfdouble, "Selling two hard pads, barely used. Write to me.", 2 * 24);
    public static readonly CommentItem DrawnFeet = By(SamplePlayers.Padawan, "I drew my feet for all of it: https://stepnotes.example.com/odin-d23", 24);
    public static readonly CommentItem ItsVideo = By(SamplePlayers.Pepperjack, "**This** is the run I mean:\nhttps://www.youtube.com/watch?v=odin&t=95", 26) with { Likes = 1 };
    public static readonly CommentItem TheLongest = By(SamplePlayers.LongestName, Long, 40 * 24) with { Likes = 12 };
    public static readonly CommentItem FromKorean = By(SamplePlayers.Narae, "Spend your legs early and your feet won’t come off the pads in this drill.", 30) with { Likes = 3, Second = 97m, Original = new CommentOriginal(Words("초반에 다리를 다 써 버리면 이 드릴에서 발이 패드에서 안 떨어집니다."), "한국어") { Tag = "ko" } };
    public static readonly CommentItem NotTranslatedYet = By(SamplePlayers.Rocio, "Talón, punta, talón. No lo saltes.", 1) with { IsQueued = true };
    public static readonly CommentItem Answered = By(SamplePlayers.Haneul, "Start the first run on your right foot and every turn after it comes out facing forward. Took me a month to notice.", 3 * 24) with
    {
        Likes = 4, Answers = [Answer(SamplePlayers.Twistr, "That was it. 986 the same evening.", 2 * 24) with { Likes = 1 }]
    };

    public static readonly IReadOnlyList<CommentItem> YourNotes =
    [
        Note("Turn left. Right ends on the wrong foot.", 27) with { Second = 80.5m, IsEdited = true },
        Note("986 with the bar in the bracket run only. Two S18s before it, not four.", 20 * 24)
    ];

    public static readonly IReadOnlyList<CommentItem> Gone =
    [
        Stub(CommentGone.Removed, Answer(SamplePlayers.Kiri, "Not helpful. Everyone’s first pass of a D20 looks like that.", 90 * 24) with { Likes = 6 }),
        Stub(CommentGone.Deleted, Answer(SamplePlayers.Brackets, "Good call, that worked.", 95 * 24) with { Likes = 1 }),
        Stub(CommentGone.WithItsAccount, Answer(SamplePlayers.Solene, "Same here, left foot first.", 100 * 24) with { Likes = 2 })
    ];

    public static readonly IReadOnlyList<CommentItem> Reported =
    [
        By(SamplePlayers.Luzia, "The right machine reads the corners better. Take that one for the bracket run.", 4) with { Likes = 3, May = AsAModerator },
        By(SamplePlayers.Brackets, "First pass without the bar on Thursday. It only took eleven months.", 24) with { Likes = 2, May = AsAModerator },
        By(SamplePlayers.Maplebar, "Anyone up for this one on Saturday?", 2 * 24) with { Likes = 1, May = AsAModerator },
        HardPads with { May = AsAModerator },
        By(SamplePlayers.Kiri, "980 today. Two goods in the drill.", 5 * 24) with { Likes = 2, May = AsAModerator },
        By(SamplePlayers.Neonpad, "Which speed does everyone read this at?", 6 * 24) with { Likes = 1, May = AsAModerator }
    ];

    public static readonly IReadOnlyList<CommentItem> AboutParadoxx = new (PlayerCard Who, string Said, int HoursAgo, int Likes)[]
    {
        (SamplePlayers.Halfdouble, "Broke ten seconds before the end. Going again tomorrow.", 1, 2), (SamplePlayers.Kiri, "My first 26. I won’t be walking tomorrow.", 3, 14), (SamplePlayers.Padawan, "What do people play the week before they pass this?", 6, 1),
        (SamplePlayers.Otterpop, "Water first. Then this.", 24, 0), (SamplePlayers.Maplebar, "One step slower than my usual speed, and I could finally read it.", 2 * 24, 3), (SamplePlayers.Twistr, "An A before lunch, a B after it.", 2 * 24, 6),
        (SamplePlayers.Dewi, "Played it once to see. I’ve seen it.", 3 * 24, 1), (SamplePlayers.Quadrant, "The song is so good that I keep coming back to fail it.", 3 * 24, 2), (SamplePlayers.Marisol, "Long sleeves were a mistake.", 4 * 24, 4),
        (SamplePlayers.Holdtight, "Bar the whole way. No shame.", 5 * 24, 7), (SamplePlayers.Jonas, "Does anyone pass this without the bar?", 5 * 24, 0), (SamplePlayers.Solene, "Two years between my first try and my first pass.", 6 * 24, 3),
        (SamplePlayers.Mateo, "I stopped looking at the life bar. It helped.", 6 * 24, 2), (SamplePlayers.Brackets, "Warm up longer than you think. I need eight charts.", 20 * 24, 5), (SamplePlayers.Luzia, "Somebody cheered me on from the door. Still broke.", 22 * 24, 1),
        (SamplePlayers.Zeromiss, "Pass it twice before you chase the score.", 24 * 24, 6), (SamplePlayers.Pepperjack, "Shoes matter more here than anywhere else.", 27 * 24, 0), (SamplePlayers.Kaiju7, "If your legs go, your eyes went first. Look lower.", 30 * 24, 4),
        (SamplePlayers.Rocio, "My friend filmed it. I look like I’m running for a bus.", 34 * 24, 2), (SamplePlayers.LongestName, Long, 37 * 24, 12), (SamplePlayers.Haneul, "Fourth month on this. I like it more every week.", 41 * 24, 3),
        (SamplePlayers.Wolfgait, "Eat something. Not too much.", 48 * 24, 1), (SamplePlayers.Narae, "Passed. That’s all I wanted to say.", 60 * 24, 5)
    }.Select(each => By(each.Who, each.Said, each.HoursAgo) with { Likes = each.Likes }).ToArray();

    public static CommentItem By(PlayerCard who, string words, double hoursAgo) => new(Guid.NewGuid(), Moments.Now.AddHours(-hoursAgo)) { By = who, Words = Words(words), May = OnAnyoneElses };

    public static CommentItem Answer(PlayerCard who, string words, double hoursAgo) => By(who, words, hoursAgo) with { May = WhereYouCantPost };

    public static CommentItem FromYou(string words, double hoursAgo = 0) => By(SamplePlayers.Nightjar, words, hoursAgo) with { Mark = PlayerMark.You, May = OnYours };

    public static CommentItem Note(string words, double hoursAgo = 0) => new(Guid.NewGuid(), Moments.Now.AddHours(-hoursAgo)) { IsNote = true, Words = Words(words), May = OnANote };

    public static CommentItem ForAVisitor(CommentItem comment) => comment with { May = CommentRights.None, IsLiked = false, Mark = PlayerMark.None, Answers = comment.Answers.Select(ForAVisitor).ToArray() };

    public static IReadOnlyList<CommentPart> Words(string text)
    {
        var (parts, at) = (new List<CommentPart>(), 0);
        foreach (Match address in AnAddress().Matches(text))
        {
            if (address.Index > at) parts.Add(new CommentPart(text[at..address.Index]));
            parts.Add(new CommentPart(address.Value) { Href = address.Value, IsTrusted = address.Value.StartsWith("https://www.youtube.com/", StringComparison.Ordinal) });
            at = address.Index + address.Length;
        }

        if (at < text.Length) parts.Add(new CommentPart(text[at..]));
        return parts;
    }

    private static CommentItem Stub(CommentGone gone, CommentItem answer) => new(Guid.NewGuid(), answer.At) { Gone = gone, Answers = [answer] };

    private static Audience Community(string name) => new(name, name) { Group = "Communities" };

    [GeneratedRegex(@"https?://[^\s<>""]*[^\s<>"".,;:!?')]")]
    private static partial Regex AnAddress();
}
