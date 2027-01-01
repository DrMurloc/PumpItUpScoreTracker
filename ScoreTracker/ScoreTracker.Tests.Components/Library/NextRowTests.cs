using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class NextRowTests : ComponentTestBase
{
    private static readonly Regex EachDrawingsOwn = new("(?<=[\" ])(pop|help|own|folder|row|name|why|ask|field|login|seg|set|tick|flip|tabs|search|file|pick|graph|sort|filters|levels|comment|say|rules|menu)-[0-9a-f]+(?=(-[a-zA-Z0-9-]+)?[\" ])|(?<= blazor:on[a-z]+=\")[0-9]+(?=\")|(?<= blazor:elementReference=\")[0-9a-f-]*(?=\")", RegexOptions.Compiled, TimeSpan.FromSeconds(10));

    private static readonly Func<string, CancellationToken, Task<IReadOnlyList<Found<string>>>> NothingYet = (_, _) => Task.FromResult<IReadOnlyList<Found<string>>>([]);

    private static readonly PlayMark InTheTop50 = new(PlayMarkKind.Top50, "6th", "In your PUMBILITY top 50");

    private static readonly ChartItem First = SampleScores.On("Odin D23", MixEnum.Phoenix2) with { Yours = [ChartState.ToDo, ChartState.Top50], Note = "#11 of 94 peers", Picked = true, Skills = [new("Twists", SkillKind.Twists) { Core = true }] };

    private static readonly ChartItem Next = SampleScores.On("Further S24", MixEnum.Phoenix);

    private static readonly Column<SampleScore>[] Best = [new("Chart", score => score.Name), new("Score", score => score.Number) { Number = true, Drop = 1 }];

    private static readonly RenderFragment ByWeek = line =>
    {
        line.OpenComponent<LineGraph>(0);
        line.AddMultipleAttributes(1, new Dictionary<string, object> { ["Label"] = "PUMBILITY, by week", ["Series"] = SampleGraphs.YourPumbility, ["XAxis"] = SampleGraphs.Weeks, ["YAxis"] = SampleGraphs.Pumbility });
        line.CloseComponent();
    };

    private static readonly RenderFragment ByLevel = bars =>
    {
        bars.OpenComponent<BarGraph>(0);
        bars.AddMultipleAttributes(1, new Dictionary<string, object> { ["Label"] = "Your top 50, by level", ["BarHead"] = "Level", ["Bars"] = SampleBars.ByLevel, ["YAxis"] = SampleGraphs.Charts });
        bars.CloseComponent();
    };

    private static readonly IReadOnlyDictionary<Type, (string Setting, object? One, object? Next)[]> Parts = new Dictionary<Type, (string Setting, object? One, object? Next)[]>
    {
        [typeof(DifficultyBubble)] = [("Chart", SampleCharts.Odin, SampleCharts.Cleaner), ("Mix", MixEnum.Phoenix2, MixEnum.XX), ("Href", "#", null)],
        [typeof(Jacket)] = [("Song", SampleCharts.Odin.Song, SampleCharts.Cleaner.Song), ("Fade", false, true), ("Grey", true, false)],
        [typeof(ChartName)] = [("Chart", SampleCharts.Odin, SampleCharts.LongestName), ("Mix", MixEnum.Phoenix2, MixEnum.Phoenix), ("Note", "Gram", null), ("ShowPicture", true, false)],
        [typeof(SkillTag)] = [("Name", "Twists", "Drills"), ("Category", SkillKind.Twists, SkillKind.StaminaAndRuns), ("Amount", "22%", null), ("Core", true, false)],
        [typeof(GameArt)] = [("Art", ArtKind.Grade, ArtKind.Plate), ("Name", "SSS+", "Perfect Game"), ("Mix", MixEnum.Phoenix2, MixEnum.XX), ("Off", false, true)],
        [typeof(Score)] = [("Value", new ScoreEntry(986_593, PhoenixPlate.MarvelousGame), new ScoreEntry(897_482, ScoreResult.Broken)), ("Mix", MixEnum.Phoenix2, MixEnum.Rise)],
        [typeof(Judgements)] = [("Counts", new JudgementCounts(886, 13, 2, 1, 2, 781), new JudgementCounts(1159, 0, 0, 0, 0)), ("Size", Size.Medium, Size.Small)],
        [typeof(PlayMarks)] = [("Items", new[] { new(PlayMarkKind.Gain, "+7.6", "What this play added to your PUMBILITY"), InTheTop50, new(PlayMarkKind.Tries, "12 tries", "Attempts before this clear") }, new[] { InTheTop50 })],
        [typeof(Change)] = [("By", 55d, -3.24), ("Of", ChangeKind.Places, ChangeKind.Amount), ("Since", "last week", null)],
        [typeof(ValueTag)] = [("Value", "364.07", "+4.9"), ("Unit", "pts", null), ("Hollow", true, false)],
        [typeof(PlayerName)] = [("Player", SamplePlayers.Twistr, SamplePlayers.Kaiju7), ("Mark", PlayerMark.Rival, PlayerMark.None), ("Note", "Pass Pusher", null)],
        [typeof(PlayerFace)] = [("Player", SamplePlayers.Twistr, SamplePlayers.Padawan)],
        [typeof(Monogram)] = [("Name", "Bay Area Pump", "Set Planner"), ("Picture", null, SamplePictures.OfATool)],
        [typeof(PlaystyleTag)] = [("Playstyle", RecapPlayerType.PassPusher, RecapPlayerType.Perfectionist), ("Short", false, true)],
        [typeof(TitleBadge)] = [("Name", "DIAMOND LV.4", "[S] EXPERT LV.4"), ("Mix", MixEnum.Phoenix2, MixEnum.Phoenix), ("ShowName", false, true)],
        [typeof(ProgressBar)] = [("Value", 737.55, 12d), ("Max", 1000d, 214d), ("Gained", 36.35, 0d), ("Label", "DIAMOND to RED BERYL", "Drills"), ("Words", null, "12 of 214")],
        [typeof(FolderBar)] = [("GradeCounts", Grades((PhoenixLetterGrade.SSS, 3), (PhoenixLetterGrade.A, 5)), Grades((PhoenixLetterGrade.AA, 4))), ("Total", 84, 4), ("Mix", MixEnum.Phoenix2, MixEnum.Phoenix)],
        [typeof(ChartCard)] = [("Item", First, Next)],
        [typeof(ChartTile)] = [("Item", First, Next), ("Value", "4:26", null)],
        [typeof(ChartRow)] = [("Item", First, Next), ("Number", "2", null), ("Facts", new[] { "2:07" }, Array.Empty<string>()), ("Joined", false, true)],
        [typeof(BorderLegend)] = [("Shown", new HashSet<ChartState> { ChartState.None, ChartState.ToDo, ChartState.Passed }, new HashSet<ChartState> { ChartState.Top50 }), ("AsMarks", true, false), ("PeerColors", true, false)],
        [typeof(OwnScore)] = [("Chart", First.Chart, Next.Chart), ("Score", First.Score, new ScoreEntry(855_091, ScoreResult.Broken)), ("Mix", MixEnum.Phoenix2, MixEnum.Phoenix), ("Standing", First.Standing, null), ("ShowPlace", true, false)],
        [typeof(TierSection)] = [("Title", "Very High", "Week of 19 Oct"), ("Color", TierColor.VeryHigh, TierColor.None), ("Count", 6, null), ("Note", "6 of 6 cleared", null)],
        [typeof(Checkbox)] = [("Label", "Phoenix 2", "Everything"), ("Value", true, false), ("Mixed", false, true), ("Note", "1,204 scores", null), ("Error", null, "Tick this to go on.")],
        [typeof(Field)] = [("Label", "Glow", "Discord"), ("Note", "Ties share a place.", null), ("Error", null, "Pick 50 or fewer."), ("Optional", true, false), ("Disabled", false, true)],
        [typeof(TextField)] = [("Label", "Match name", "Your note"), ("Value", "Semifinal, station 2", "Count eights."), ("MaxLength", 24, 500), ("Placeholder", null, "Final"), ("Error", "Give it a name.", null), ("InputType", TextType.Text, TextType.Url)],
        [typeof(NumberField<int>)] = [("Label", "Cards per draw", "Rest"), ("Value", 7, 1234), ("Min", 1, null), ("Max", 30, null), ("Step", 1, 5), ("Buttons", true, false), ("Quick", new[] { 3, 7 }, null), ("Unit", null, "sec"), ("Error", "That’s one too many.", null)],
        [typeof(SearchPicker<string>)] = [("Label", "Artist", "Add a rival"), ("Search", NothingYet, NothingYet), ("Value", "USAO", "Doin"), ("Placeholder", "Name", null), ("Recent", new[] { new Found<string>("Doin", FoundKind.Plain, "Doin") }, null), ("Error", null, "Pick somebody.")],
        [typeof(DateField)] = [("Label", "Expires", "Sessions before"), ("Value", new DateOnly(2026, 10, 14), null), ("Min", new DateOnly(2026, 10, 21), null), ("Max", null, new DateOnly(2026, 12, 31)), ("Note", null, "Without a day the invite never expires."), ("Optional", true, false)],
        [typeof(FileDrop)] = [("Label", "Photo of the result screen", "Scores file"), ("Accept", "image/*", ".csv"), ("MaxMb", 10, 2), ("Camera", true, false), ("PreviewUrl", "/photos/7.jpg", null), ("Progress", .4, null), ("Error", null, "There’s no Score column in it.")],
        [typeof(LoginFields)] = [("Value", new PiuLogin("TWISTR", "", true), new PiuLogin("NARAE")), ("Error", null, "piugame.com said no."), ("CanRemember", true, false)],
        [typeof(Segmented<string>)] = [("Label", "Period", "Charts"), ("Items", Answers("Daily", "Weekly", "Monthly"), Answers("Any", "Passed")), ("Value", "Weekly", "Any"), ("Block", true, false), ("Size", Size.Small, Size.Medium)],
        [typeof(Tabs)] = [("Label", "Pages", "Parts"), ("Items", new TabItem[] { new("Rankings", "/a"), new("Members", "/b") { Count = 2 } }, new TabItem[] { new("Scores", "/c"), new("Stats", "/d"), new("History", "/e") }), ("Value", "/b", "/c")],
        [typeof(ChoiceChips<string>)] = [("Label", "Song type", "Channels"), ("Items", Answers("Arcade", "Remix"), Answers("K-Pop", "Xross", "Original")), ("Values", new HashSet<string> { "Remix" }, new HashSet<string> { "K-Pop", "Original" }), ("AllAndNone", true, false), ("Note", null, "Draws from two."), ("OneStays", false, true)],
        [typeof(ChoiceCards<string>)] = [("Label", "Glow", "Who can join"), ("Items", Answers("On", "Off"), Answers("Public", "Private", "Invite")), ("Value", "Off", "Invite"), ("PerLine", 2, 1)],
        [typeof(RadioList<string>)] = [("Label", "Glow", "Who may invite"), ("Items", Answers("On", "Off"), Answers("Everyone", "Admins", "Nobody")), ("Value", "Off", "Nobody"), ("Error", null, "Pick one to go on.")],
        [typeof(PicturePick)] = [("Label", "Plate", "Grade"), ("Art", ArtKind.Plate, ArtKind.Grade), ("Mix", MixEnum.Phoenix2, MixEnum.XX), ("Value", "Marvelous Game", "S"), ("Optional", true, false), ("Error", null, "Pick the grade you got.")],
        [typeof(SignInChoices)] = [("ReturnTo", "/", "/Account"), ("Connected", null, new HashSet<SignInWay> { SignInWay.Discord, SignInWay.PiuGame }), ("Note", "Your password is never stored.", null)],
        [typeof(Switch)] = [("Label", "My rivals", "Public profile"), ("Value", true, false), ("Busy", true, false), ("Error", null, "That didn’t save.")],
        [typeof(SettingRow)] = [("Label", "Scores", "PUMBILITY"), ("Note", null, "What the chart is worth to you."), ("Saved", SaveState.Failed, SaveState.Saved), ("Child", false, true)],
        [typeof(Select<string>)] = [("Label", "Board", "Reason"), ("Items", Answers("World", "Rivals"), Answers("Other", "Not relevant")), ("Value", "Rivals", "Gone since"), ("NoneWords", "Any", null)],
        [typeof(RangeSlider)] = [("Label", "BPM", "Song length"), ("Min", 80d, 60d), ("Max", 260d, 380d), ("Step", 1d, 5d), ("Value", new NumberSpan(120, 180), new NumberSpan(60, 60)), ("NoneWords", "Any", null), ("Ticks", new double[] { 80, 260 }, null)],
        [typeof(ScoreField)] = [("Label", "Score", "Your score"), ("Mix", MixEnum.Phoenix2, MixEnum.Rise), ("Value", 1_000_001, 986_540), ("Error", null, "That chart has no such score."), ("Optional", true, false)],
        [typeof(ScoreForm)] = [("Chart", First.Chart, Next.Chart), ("Mix", MixEnum.Phoenix2, MixEnum.Rise), ("Before", First.Score, new ScoreEntry(855_091, ScoreResult.Broken)), ("Keep", ScoreKeep.Higher, ScoreKeep.Typed), ("SaveWords", "Record", "Send"), ("Busy", true, false), ("Error", "That didn’t save.", null)],
        [typeof(MixPicker)] = [("Label", "Mix", "Record to"), ("Mixes", Mixes.Primary, new[] { MixEnum.Phoenix, MixEnum.Phoenix2 }), ("Value", MixEnum.XX, MixEnum.Phoenix), ("NoneWords", "All mixes", null)],
        [typeof(ListBar)] =
        [
            ("CountWords", "16 charts", "2 charts"), ("Filters", new AppliedFilter[] { new("Level") { Value = "S22" }, new("Not passed") }, new AppliedFilter[] { new("Not passed") }), ("Load", Load.Refreshing, Load.Ready),
            ("Sorts", SampleOrder.Of("PUMBILITY", "Level"), SampleOrder.Of("Length", "Chart", "Score")), ("Sort", new SortBy("Level", Down: false), new SortBy("Chart", Down: true))
        ],
        [typeof(Pager)] = [("Page", 2, 25), ("Count", 180, 1204), ("PageHref", (int page) => $"?page={page}", (int page) => $"?page={page}")],
        [typeof(NextStep)] = [("Reached", "LV.8", "LV.9"), ("Goal", "LV.9", null), ("Value", 17388.67, 20697.38), ("Low", 17100d, 20000d), ("High", 17400d, null), ("Gap", "11.33 to go", ""), ("Ways", new[] { First with { Value = "+4.9" } }, Array.Empty<ChartItem>())],
        [typeof(TitleLadder)] = [("Name", "BRACKET", "PRIME"), ("Mix", MixEnum.Phoenix2, MixEnum.Phoenix), ("Steps", SampleTitles.Steps("BRACKET", "1:earned|2:40|3"), SampleTitles.Bosses[2].Steps), ("Words", "1 of 3", "1 of 2")],
        [typeof(ConfirmButton)] = [("Question", "Ban Haneul from Bay Area Pump?", "Delete “Finals”?"), ("Yes", "Ban Haneul", "Delete preset"), ("Note", "They can’t rejoin until someone lifts it.", null), ("Icon", null, IconName.Delete), ("ChildContent", (RenderFragment)(b => b.AddContent(0, "Ban")), null)],
        [typeof(CopyButton)] = [("Label", "Copy link", "Copy invite link"), ("Text", "https://example.com/7", "https://example.com/8"), ("IconOnly", true, false)],
        [typeof(ShareButton)] = [("Label", "Share", "Share this session"), ("Href", "/Charts/phoenix-2/odin/d23", null), ("Title", "Odin D23", null), ("IconOnly", false, true)],
        [typeof(Line)] = [("Kind", LineKind.Careful, LineKind.Picked), ("Tone", Tone.Plain, Tone.Caution), ("Planned", true, false)],
        [typeof(LineEnd)] = [("Id", "Step Stats", "Set Planner"), ("From", "own", "all"), ("Kind", LineKind.Picked, null), ("Label", "Step Stats can read your scores", null), ("Off", true, false), ("Several", false, true)],
        [typeof(LineStart)] = [("Id", "own", "all"), ("Kind", LineKind.Picked, null), ("Name", "NIGHTJAR", null), ("Figure", "8", null), ("Words", "tools can read your scores", null)],
        [typeof(SmallBars)] = [("Items", new SmallBar[] { new(5), new(1, 3), new(0) { Unknown = true } }, new SmallBar[] { new(2, 1), new(4) })],
        [typeof(FormStep)] = [("State", FormStepState.Changed, FormStepState.Open)],
        [typeof(PartMap)] = [("Label", "How it’s doing", "What if"), ("Columns", SampleArcade.SlowDatabase.Columns, SampleArcade.IfCardsStop.Columns), ("Left", SampleArcade.SlowDatabase.Left, SampleArcade.IfCardsStop.Left), ("Right", SampleArcade.SlowDatabase.Right, SampleArcade.IfCardsStop.Right), ("Ground", SampleArcade.SlowDatabase.Ground, SampleArcade.IfCardsStop.Ground), ("Ties", SampleArcade.SlowDatabase.Ties, SampleArcade.IfCardsStop.Ties), ("Cause", SampleArcade.SlowDatabase.Cause, SampleArcade.IfCardsStop.Cause)],
        [typeof(DayWall)] = [("Label", "Every job", "Prices"), ("Today", SampleArcade.Today, SampleArcade.Today.AddDays(1)), ("Amounts", SampleArcade.WhatWentOn, Array.Empty<WallAmounts>()), ("Groups", SampleArcade.EveryJob, SampleArcade.EveryJob.Skip(2).ToArray())],
        [typeof(HourTracks)] = [("Label", "A day", "Two weeks"), ("From", SampleArcade.DayFrom, SampleArcade.FortnightFrom), ("Hours", SampleArcade.Day, SampleArcade.Fortnight), ("Graphs", SampleArcade.DayGraphs, SampleArcade.FortnightGraphs), ("Marks", SampleArcade.DayMarks, Array.Empty<HourMarks>()), ("Hint", "Red is ten or more.", null)],
        [typeof(WorkRun)] = [("State", WorkState.Crashed, WorkState.Running), ("Started", DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddDays(1)), ("Usually", "2 min", null), ("Took", TimeSpan.FromSeconds(30), TimeSpan.Zero), ("Title", "Print the tickets", null), ("InAList", true, false)],
        [typeof(TickSteps)] = [("Label", "Bring it in", "Look again"), ("Steps", SampleArcade.DeliveryAt(2, failed: true), SampleArcade.DeliveryAt(1))],
        [typeof(DayLine)] = [("Title", "A token was stuck", "3 things"), ("Note", "On 9 of 14 days", null), ("TagWords", "New", null), ("Days", SampleArcade.Jams, Array.Empty<double>()), ("Open", true, false)],
        [typeof(HangsOn)] = [("Name", "Bookings", "Prices"), ("Icon", IconName.Event, IconName.Calculator), ("Needs", SampleArcade.BookingsNeeds, Array.Empty<Hanging>()), ("Feeds", SampleArcade.BookingsFeeds, SampleArcade.BookingsNeeds), ("Note", null, "Nothing else hangs on it.")],
        [typeof(Climb)] = [("Steps", SampleClimbs.InAFolder, SampleClimbs.TheFirst), ("High", 57d, 14d), ("Marks", SampleClimbs.EveryTier, SampleClimbs.TheFirstTier), ("Ink", "type-singles", null), ("Unlit", true, false), ("Label", "Single 19", "Single 17")],
        [typeof(Tries)] = [("Items", SampleClimbs.PassedOnTheFifth, SampleClimbs.StillOpen), ("Open", false, true), ("Size", Size.Large, Size.Medium), ("Ink", "type-doubles", "type-singles")],
        [typeof(BuiltCard)] = [("Title", "D23 is 20% passed", "3 better scores"), ("Tag", "Completed", null), ("Line", "4 more on top of 25", "On charts passed in May"), ("Value", "29 of 131", null), ("Unit", "passed", null), ("From", "6 Sep", null), ("To", "25 Nov", null), ("Size", Size.Large, Size.Medium), ("Beside", false, true), ("Ink", "type-doubles", null)],
        [typeof(SessionCard)] = [("Title", "Session 40", "Before sessions"), ("When", "Tue 24 Nov", "2 Mar to 8 Jun"), ("New", "40 new", "14 new"), ("Better", "1 better", "3 better"), ("Plays", "55 plays", "1 play"), ("News", "PUMBILITY +17", null), ("Meta", "Phoenix 2 import", "Phoenix 2"), ("Current", true, false), ("Off", false, true)],
        [typeof(ImportBar)] = [("Title", "20 of 35 saved", "The last import was cut short"), ("Note", null, "Everything it saved is already in."), ("Tone", Tone.Plain, Tone.Caution), ("Busy", true, false), ("Part", .49, null), ("Button", "Importing", "Import again"), ("Disabled", false, true)],
        [typeof(FolderPicker)] = [("Mix", MixEnum.Phoenix2, MixEnum.Rise), ("Value", new Folder(ChartType.Single, 21), new Folder(ChartType.HalfDouble, 12)), ("AllowAll", true, false)],
        [typeof(LevelMap)] =
        [
            ("Mix", MixEnum.Phoenix2, MixEnum.Rise), ("Folders", SampleLevels.ArcadeOnly(), SampleLevels.Of(MixEnum.Rise)), ("Lit", SampleLevels.S(20, 22), SampleLevels.D(12, 13, MixEnum.Rise)), ("Suggested", true, false), ("Slim", false, true),
            ("Others", new[] { new LevelGroup(SampleLevels.D(21, 23), 2) }, Array.Empty<LevelGroup>()), ("LeftOutBy", "Arcade only", null), ("Opens", "charts", null)
        ],
        [typeof(LevelSpan)] = [("Mix", MixEnum.Phoenix2, MixEnum.Rise), ("Levels", SampleLevels.S(20, 22), SampleLevels.D(12, 13, MixEnum.Rise)), ("Of", SampleLevels.Folders(MixEnum.Phoenix2), SampleLevels.Folders(MixEnum.Rise)), ("Size", ArtSize.Row, ArtSize.Tile)],
        [typeof(LevelSpread)] = [("Charts", SampleLevels.OfAStepArtist, new Dictionary<Folder, int> { [new Folder(ChartType.Double, 29)] = 3 }), ("FolderHref", (Folder folder) => $"/Charts?Filter={folder}", null)],
        [typeof(MixBar)] = [("Mix", MixEnum.Phoenix2, MixEnum.XX), ("Counts", SampleMixes.Charts, SampleMixes.Found), ("Passed", SampleMixes.Passed, null), ("Looked", new[] { MixEnum.Nx }, SampleMixes.Between(MixEnum.Nx, MixEnum.Fiesta2)), ("You", true, false), ("Viewer", SamplePlayers.Twistr, null), ("Of", ListOf.Charts, ListOf.Songs), ("Since", 1999, null)],
        [typeof(QuickFilter)] = [("Label", "Not passed", "Uprated from Phoenix"), ("Charts", 3300, 0), ("Songs", SampleQuick.Five[0].Songs, Array.Empty<Song>()), ("On", true, false)],
        [typeof(SearchLine)] = [("Count", 5000, 1), ("Of", ListOf.Charts, ListOf.StepArtists), ("Where", "NX to Fiesta 2", null), ("Value", "beethovn", "banya"), ("Meant", "beethoven virus", null)],
        [typeof(LevelTrail)] = [("Chart", SampleTrails.SlamS18.Chart, SampleTrails.NineteenFortyEight.Chart), ("Stops", SampleTrails.SlamS18.Stops, SampleTrails.NineteenFortyEight.Stops), ("Size", Size.Medium, Size.Small), ("Href", "/Songs/slam", null)],
        [typeof(SongTrails)] = [("Charts", SampleTrails.Slam, SampleTrails.Passacaglia), ("Mix", MixEnum.Phoenix2, MixEnum.Phoenix), ("Years", SampleTrails.Years, null)],
        [typeof(SongCard)] = [("Item", SampleSongItems.On(MixEnum.Phoenix2)[0], SampleSongItems.On(MixEnum.Phoenix2)[3]), ("WithSongs", SampleSongItems.MixesWithSongs, Mixes.Primary), ("Density", UiDensity.Comfortable, UiDensity.Table)],
        [typeof(SongList)] = [("Items", SampleSongItems.On(MixEnum.Phoenix2), SampleSongItems.On(MixEnum.Phoenix)), ("WithSongs", SampleSongItems.MixesWithSongs, Mixes.Primary), ("Density", UiDensity.Table, UiDensity.Compact)],
        [typeof(DrawnChart)] = [("Chart", SampleDraw.GoodNight, SampleDraw.MilK), ("Mix", MixEnum.Phoenix2, MixEnum.Phoenix), ("Fate", ChartFate.Protected, ChartFate.Open), ("Stays", CardStay.No, CardStay.Kept), ("SteppedBack", false, true), ("Opens", null, "card"), ("Turns", 2, null)],
        [typeof(QrCode)] = [("Address", "https://example.com/7", "https://example.com/8"), ("Label", "Code for this match", "Code for this tournament")],
        [typeof(StatPicks<string>)] = [("Label", "What lights the map", "What lights the faces"), ("Items", new Choice<string>[] { new("played", "played") { Figure = "26" }, new("titles", "titles") { Figure = "+27" } }, new Choice<string>[] { new("played", "played"), new("passes", "passes") { Figure = "+647" } }), ("Value", "titles", "played")],
        [typeof(DayBars)] = [("Days", SampleLights.Days(), SampleLights.Days(SampleStat.Titles)), ("Today", SampleLights.Today, SampleLights.Today.AddDays(1)), ("Value", 14, null), ("Earned", false, true)],
        [typeof(AskBar)] = [("Title", "You’re not on the map yet.", "Where in the United States?"), ("CanWait", true, false)],
        [typeof(FaceField<SampleMember>)] = [("Players", SampleLights.Crowd, SampleLights.FourFriends), ("Earned", null, "titles")],
        [typeof(LightDisc)] = [("Lights", 108, 4), ("Bright", 8, 1), ("Lit", 18, 2), ("Earned", false, true), ("HasYou", true, false), ("Size", 46, 40)],
        [typeof(LightMap)] = [("Label", "Where people play", "The first day"), ("Places", SampleMap.Week, SampleMap.FirstDay), ("World", SampleMap.Everybody, SampleMap.Everywhere(SampleStat.Titles)), ("Communities", SampleMap.Communities, Array.Empty<LightCommunity>()), ("Legend", SampleMap.Legend, new LightLegend("今日", "過去7日", "それ以前")), ("Inside", "europe", "us"), ("Value", "Step Society", null), ("Earned", false, true), ("OnADay", false, true), ("You", "us-or", "us-notset"), ("Waiting", null, new WaitingLight("Set your state", "home") { AlsoInside = "us" })],
        [typeof(Skyline)] = [("Streets", SampleSessions.Forty.Streets, SampleSessions.MostlyDoubles.Streets), ("Mix", MixEnum.Phoenix2, MixEnum.Phoenix), ("Label", "Charts passed", "Everything passed so far"), ("At", 39, 2), ("Live", true, false), ("Busy", false, true)],
        [typeof(SessionStrip)] = [("Bars", SampleSessions.Forty.Bars, SampleSessions.MostlyDoubles.Bars), ("Value", 39, 2), ("Label", "Which session is shown", "Session"), ("Moves", "sky", "towers"), ("Note", "Press or drag to go back", null), ("From", "23 Aug", null), ("To", "22 Nov", "10 Sep"), ("Next", true, false)],
        [typeof(NightSky)] = [("Columns", SampleSessions.Forty.Night(39), SampleSessions.Forty.Night(3))],
        [typeof(Comment)] = [("Item", SampleComments.FromKorean, SampleComments.Shoes), ("CameFor", SampleComments.FromKorean.Id, null)],
        [typeof(CommentThread)] = [("Items", SampleComments.Reported, SampleComments.YourNotes), ("Audiences", SampleComments.Yours, SampleComments.OfManyCommunities), ("Audience", SampleComments.BayAreaPump, SampleComments.Notes), ("Order", CommentOrder.Newest, null), ("Languages", SampleComments.Languages, Array.Empty<Choice<string>>()), ("Needs", CommentNeeds.Rules, CommentNeeds.None), ("You", SamplePlayers.Nightjar, SamplePlayers.Haneul)],
        [typeof(Table<SampleScore>)] = [("Label", "Your best charts", "Played last"), ("Columns", Best, Best[..1]), ("Items", SampleScores.TopFifty.Take(3).ToArray(), SampleScores.TopFifty.Skip(2).Take(3).ToArray()), ("RowMark", (SampleScore score) => score.Rank == 3 ? RowMark.Picked : RowMark.None, null)],
        [typeof(LineGraph)] = [("Label", "PUMBILITY, by week", "Singles level, by week"), ("Series", SampleGraphs.YourPumbility, SampleGraphs.SinglesLevel), ("XAxis", SampleGraphs.Weeks, SampleGraphs.Weeks), ("YAxis", SampleGraphs.Pumbility, SampleGraphs.SinglesLevels), ("Threshold", new GraphMark(17_800, "DIAMOND LV.5"), null)],
        [typeof(BarGraph)] = [("Label", "Your top 50, by level", "Your night and TWISTR’s"), ("BarHead", "Level", "Chart"), ("Bars", SampleBars.ByLevel, SampleBars.TwoNights), ("YAxis", SampleGraphs.Charts, SampleBars.OfTheRun), ("Horizontal", false, true)],
        [typeof(GraphCard)] = [("Title", "PUMBILITY", "Your top 50, by level"), ("Answer", "Up 397 since 29 July.", null), ("Keys", Array.Empty<GraphKey>(), SampleBars.SinglesAndDoubles), ("ChildContent", ByWeek, ByLevel)]
    };

    public static TheoryData<string> Names() => new(Parts.Keys.Select(part => part.Name));

    public NextRowTests()
    {
        this.RenderStatic();
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void TheNextOneUnderTheSameTagLooksAsIfItHadBeenDrawnFirst(string name)
    {
        var part = Parts.Keys.Single(each => each.Name == name);
        var place = Draw(part, isNext: false);
        var one = Drawn(place);

        place.SetParametersAndRender(p => p.Add(d => d.Parameters, Settings(part, isNext: true)));

        Assert.Equal(Drawn(Draw(part, isNext: true)), Drawn(place));
        Assert.NotEqual(one, Drawn(place));
    }

    private IRenderedComponent<DynamicComponent> Draw(Type part, bool isNext) =>
        RenderComponent<DynamicComponent>(p => p.Add(d => d.Type, part).Add(d => d.Parameters, Settings(part, isNext)));

    private static Dictionary<string, object> Settings(Type part, bool isNext) => Parts[part].ToDictionary(set => set.Setting, set => (isNext ? set.Next : set.One)!);

    private static string Drawn(IRenderedFragment place) => EachDrawingsOwn.Replace(place.Markup, "");

    private static Choice<string>[] Answers(params string[] words) => words.Select((word, at) => new Choice<string>(word, word) { Count = at }).ToArray();

    private static Dictionary<PhoenixLetterGrade, int> Grades(params (PhoenixLetterGrade Grade, int Charts)[] counts) => counts.ToDictionary(count => count.Grade, count => count.Charts);
}
