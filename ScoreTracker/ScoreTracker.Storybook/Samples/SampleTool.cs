namespace ScoreTracker.Storybook;

public sealed record SampleTool(string Name, string Maker, string Note)
{
    public static readonly SampleTool StepStats = new("Step Stats", "Kiri", "Your score spread in every folder, on one page you can share.");
    public static readonly SampleTool SessionMirror = new("Session Mirror", "QUADRANT", "Keeps a copy of your play history.");
    public static readonly SampleTool ComboCoach = new("Combo Coach", "Narae", "Finds the passages where your combo breaks.");
    public static readonly SampleTool SetPlanner = new("Set Planner", "KAIJU7", "Plans a set night from the charts you still miss.");
    public static readonly SampleTool RivalTally = new("Rival Tally", "WOLFGAIT", "Who passed whom this week.");
    public static readonly SampleTool StaminaNotes = new("Stamina Notes", "Marisol", "How long your long sets really are.");
    public static readonly SampleTool WarmUpTimer = new("Warm-up Timer", "Jonas", "Counts down to your first hard chart.");
    public static readonly SampleTool StreamOverlay = new("Stream Overlay", "TWISTR", "Shows your last score on your stream.");
    public static readonly SampleTool CabinetAtlas = new("Cabinet Atlas", "Dewi", "Where the cabinets are, and which mix they run.");
    public static readonly SampleTool ArrowAlmanac = new("Arrow Almanac", "NIGHTJAR", "Your best score on every chart, one page a folder.");

    public static readonly IReadOnlyList<SampleTool> ThroughSharing = [ComboCoach, SetPlanner, RivalTally, StaminaNotes, WarmUpTimer];

    public string CanRead => $"{Name} can read your scores";
}
