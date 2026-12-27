using System.Globalization;
using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public enum SampleStat
{
    Played,
    Titles,
    Pumbility,
    Passes,
    Folders,
    Levels
}

public sealed record SampleMember(PlayerCard Player) : FieldPlayer(Player)
{
    public IReadOnlyDictionary<SampleStat, int[]> Did { get; init; } = new Dictionary<SampleStat, int[]>();
}

public static class SampleLights
{
    private const int Weeks = 28;
    private const int Lit = 26;
    private const int Bright = 8;
    private const int Everybody = 108;

    public static readonly DateOnly Today = new(2026, 12, 26);

    private static readonly DateTimeOffset Now = new(2026, 12, 26, 20, 40, 0, TimeSpan.Zero);

    private static readonly IReadOnlyDictionary<SampleStat, (string One, string Many)> Words = new Dictionary<SampleStat, (string, string)>
    {
        [SampleStat.Played] = ("played", "played"), [SampleStat.Titles] = ("title", "titles"), [SampleStat.Pumbility] = ("PUMBILITY", "PUMBILITY"), [SampleStat.Passes] = ("pass", "passes"),
        [SampleStat.Folders] = ("folder cleared", "folders cleared"), [SampleStat.Levels] = ("level reached", "levels reached")
    };

    private static readonly IReadOnlyDictionary<SampleStat, int[]> Counts = new Dictionary<SampleStat, int[]>
    {
        [SampleStat.Played] = [17, 9, 7, 8, 11, 10, 14, 13, 8, 10, 12, 12, 7, 16, 12, 12, 10, 12, 3, 8, 14, 17, 9, 9, 9, 9, 9, 8],
        [SampleStat.Titles] = [6, 2, 0, 3, 4, 1, 7, 5, 2, 3, 4, 6, 1, 8, 5, 2, 3, 4, 0, 2, 9, 6, 3, 2, 4, 3, 5, 4],
        [SampleStat.Pumbility] = [1210, 604, 318, 590, 822, 446, 1385, 990, 402, 610, 744, 903, 288, 1502, 811, 640, 512, 735, 96, 377, 1296, 1188, 512, 604, 688, 540, 702, 526],
        [SampleStat.Passes] = [168, 82, 51, 77, 102, 66, 171, 134, 60, 85, 97, 118, 40, 190, 104, 88, 71, 95, 12, 54, 150, 143, 77, 81, 96, 74, 92, 84],
        [SampleStat.Folders] = [1, 0, 0, 0, 1, 0, 0, 2, 0, 0, 0, 1, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0],
        [SampleStat.Levels] = [2, 1, 0, 0, 1, 1, 3, 2, 0, 1, 0, 2, 0, 3, 1, 1, 0, 1, 0, 0, 2, 3, 1, 1, 2, 0, 2, 1]
    };

    private static readonly PlayerCard[] Known =
    [
        SamplePlayers.Zeromiss, SamplePlayers.Twistr, SamplePlayers.Padawan, SamplePlayers.Luzia, SamplePlayers.Kiri, SamplePlayers.OtherHaneul, SamplePlayers.Neonpad, SamplePlayers.Otterpop, SamplePlayers.Nightjar,
        SamplePlayers.Brackets, SamplePlayers.Mateo, SamplePlayers.Ines, SamplePlayers.Pepperjack, SamplePlayers.Rocio, SamplePlayers.Maplebar, SamplePlayers.Halfdouble, SamplePlayers.Solene, SamplePlayers.Wolfgait,
        SamplePlayers.Dewi, SamplePlayers.Sndboard, SamplePlayers.Narae, SamplePlayers.Quadrant, SamplePlayers.Marisol, SamplePlayers.Holdtight, SamplePlayers.Jonas, SamplePlayers.Haneul
    ];

    private static readonly string[] Starts = ["Neon", "Amber", "Velvet", "Quartz", "Maple", "Cobalt", "Tidal", "Ember", "Lunar", "Paper"];
    private static readonly string[] Ends = ["Heron", "Fox", "Otter", "Finch", "Moth", "Lynx", "Wren", "Koi", "Hare"];

    public static readonly IReadOnlyList<Choice<SampleStat>> Week = Enum.GetValues<SampleStat>().Select(stat => Of(stat, stat == SampleStat.Played ? Lit : Counts[stat].TakeLast(7).Sum(), stat == SampleStat.Played ? $"played, {Bright} today" : null)).ToArray();

    public static readonly IReadOnlyList<SampleMember> Crowd = Enumerable.Range(0, Everybody).Select(at => new SampleMember(at < Known.Length ? Known[at] : Named(at))
    {
        Last = Now.AddHours(-HoursAgo(at)), Ago = InShort(HoursAgo(at)), Played = at < Bright ? Light.Bright : at < Lit ? Light.Lit : Light.Dim, IsYou = at < Known.Length && Known[at] == SamplePlayers.Nightjar,
        Did = new Dictionary<SampleStat, int[]> { [SampleStat.Played] = DaysOf(at, 1), [SampleStat.Titles] = DaysOf(at, 2), [SampleStat.Pumbility] = DaysOf(at, 1), [SampleStat.Passes] = DaysOf(at, 1), [SampleStat.Folders] = DaysOf(at, 9), [SampleStat.Levels] = DaysOf(at, 5) }
    }).ToArray();

    public static readonly IReadOnlyList<SampleMember> FourFriends =
    [
        Friend(SamplePlayers.Padawan, "#2", 5, Light.Bright, 27, 23, 22, 21, 17, 8, 6, 0),
        Friend(SamplePlayers.Nightjar, "#1", 23, Light.Lit, 26, 24, 22, 20, 15, 14, 13, 11, 10, 9, 7, 6, 5, 4, 1) with { IsYou = true },
        Friend(SamplePlayers.Otterpop, "#3", 180, Light.Dim, 27, 17, 7),
        new SampleMember(SamplePlayers.Kiri) { Note = "No scores in this mix yet" }
    ];

    public static readonly IReadOnlyList<SampleMember> Quiet = Known.Skip(9).Take(11).Select((player, at) => new SampleMember(player) { Last = Now.AddDays(-40 - at), Ago = $"{6 + at / 3}w ago" }).ToArray();

    public static IReadOnlyList<Choice<SampleStat>> On(int? ago) => ago == null ? Week : Enum.GetValues<SampleStat>().Select(stat => Of(stat, Counts[stat][Weeks - 1 - ago.Value])).ToArray();

    public static IReadOnlyList<DayBar> Days(SampleStat stat = SampleStat.Played) => Counts[stat].Select(count => new DayBar(count, Said(stat, count))).ToArray();

    public static IReadOnlyList<SampleMember> CrowdOn(SampleStat stat, int? ago, SampleMember? picked = null) => Crowd.Select(member => member with { Shines = LightOf(member.Did[stat], ago), Picked = member.Player == picked?.Player }).ToArray();

    public static string DayOf(int? ago) => ago switch { null => "Last 7 days", 0 => "Today", 1 => "Yesterday", _ => Today.AddDays(-ago.Value).ToString("dddd d MMMM", CultureInfo.InvariantCulture) };

    public static string? Many(SampleStat stat) => stat == SampleStat.Played ? null : Words[stat].Many;

    private static Choice<SampleStat> Of(SampleStat stat, int count, string? words = null) => new(stat, words ?? (count == 1 ? Words[stat].One : Words[stat].Many)) { Figure = count == 0 ? null : Written(stat, count) };

    private static string Said(SampleStat stat, int count) => stat == SampleStat.Played ? $"{count} {(count == 1 ? "player" : "players")}" : count == 0 ? $"no {Words[stat].Many}" : $"{Written(stat, count)} {(count == 1 ? Words[stat].One : Words[stat].Many)}";

    private static string Written(SampleStat stat, int count) => stat == SampleStat.Played ? $"{count:N0}" : $"+{count:N0}";

    private static Light LightOf(int[] days, int? ago) => days.Contains(ago ?? 0) ? Light.Bright : days.Any(day => ago == null ? day < 7 : day > ago && day < ago + 7) ? Light.Lit : Light.Dim;

    private static int HoursAgo(int at) => at < Bright ? 1 + at * 2 : at < Lit ? 20 + (at - Bright) * 8 : 170 + (at - Lit) * 9;

    private static int[] DaysOf(int at, int every) => Enumerable.Range(0, Weeks).Where(day => day >= HoursAgo(at) / 24 && (day == HoursAgo(at) / 24 || (day * 7 + at * 5) % 4 == 0) && (day + at) % every == 0).ToArray();

    private static string InShort(int hours) => hours < 24 ? $"{hours}h ago" : hours < 168 ? $"{hours / 24}d ago" : $"{hours / 168}w ago";

    private static PlayerCard Named(int at) => new($"{Starts[at % Starts.Length]}{Ends[at / Starts.Length % Ends.Length]}{(at < Starts.Length * Ends.Length ? "" : "2")}");

    private static SampleMember Friend(PlayerCard player, string place, int hours, Light played, params int[] days) => new(player) { Last = Now.AddHours(-hours), Ago = InShort(hours), Note = place, Played = played, Days = days };
}
