using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public static class SampleMap
{
    private const int Weeks = 28;
    private const string UnitedStates = "us";
    private const string NotSet = "us-notset";
    private const string Never = "nobody";

    public static readonly LightLegend Legend = new("today", "last 7 days", "before");

    private static readonly IReadOnlyDictionary<SampleStat, (string One, string Many, double Share, double Each)> Stats = new Dictionary<SampleStat, (string, string, double, double)>
    {
        [SampleStat.Played] = ("played", "played", 1, 1), [SampleStat.Titles] = ("title", "titles", .6, 1.7), [SampleStat.Pumbility] = ("PUMBILITY", "PUMBILITY", .85, 97.3), [SampleStat.Passes] = ("pass", "passes", .95, 31),
        [SampleStat.Folders] = ("folder cleared", "folders cleared", .05, 1), [SampleStat.Levels] = ("level reached", "levels reached", .15, 1.2)
    };

    private static readonly Region[] World =
    [
        new(UnitedStates, "United States", "US", .17, .36,
        [
            new("us-ca", "California", 37, -119.5, 14, 1, 4), new("us-il", "Illinois", 40, -89.2, 9, 3, 3), new("us-ny", "New York", 42.9, -75.5, 7, 1, 1), new("us-fl", "Florida", 28, -81.7, 7, 1, 3),
            new("us-ma", "Massachusetts", 42.3, -71.8, 7, 0, 2), new("us-mi", "Michigan", 44, -84.7, 6, 0, 1), new("us-wa", "Washington", 47.4, -120.4, 5, 0, 2), new("us-nj", "New Jersey", 40.1, -74.6, 5, 0, 1),
            new("us-tx", "Texas", 31.5, -99.3, 5, 0, 1), new("us-co", "Colorado", 39, -105.5, 5, 1, 1), new("us-tn", "Tennessee", 35.8, -86.4, 4, 1, 0), new("us-dc", "District of Columbia", 38.9, -77, 3, 0, 2),
            new("us-or", "Oregon", 43.9, -120.5, 3, 1, 0), new("us-md", "Maryland", 39, -76.7, 3, 1, 0), new("us-mo", "Missouri", 38.4, -92.5, 3, 0, 0), new("us-mn", "Minnesota", 46.3, -94.3, 2, 0, 2),
            new("us-in", "Indiana", 39.9, -86.2, 2, 0, 0), new("us-oh", "Ohio", 40.3, -82.8, 2, 0, 2), new("us-al", "Alabama", 32.8, -86.8, 2, 0, 1), new("us-az", "Arizona", 34.3, -111.7, 2, 0, 1),
            new("us-ut", "Utah", 39.3, -111.7, 2, 0, 0), new("us-va", "Virginia", 37.5, -78.8, 2, 0, 1), new("us-wi", "Wisconsin", 44.6, -89.9, 2, 0, 0), new("us-ok", "Oklahoma", 35.6, -97.5, 1, 0, 0),
            new("us-nc", "North Carolina", 35.5, -79.4, 1, 0, 1), new("us-pa", "Pennsylvania", 40.9, -77.8, 1, 1, 0), new("us-nv", "Nevada", 39.3, -116.6, 1, 0, 0), new("us-ga", "Georgia", 32.7, -83.4, 1, 0, 0),
            new(NotSet, "Not set", 0, 0, 117, 7, 7), new("us-ak", "Alaska", 64, -152), new("us-ar", "Arkansas", 34.8, -92.4), new("us-ct", "Connecticut", 41.6, -72.7), new("us-de", "Delaware", 39, -75.5),
            new("us-hi", "Hawaii", 20.5, -157), new("us-id", "Idaho", 44.3, -114.5), new("us-ia", "Iowa", 42, -93.5), new("us-ks", "Kansas", 38.5, -98.4), new("us-ky", "Kentucky", 37.5, -85.3), new("us-la", "Louisiana", 31, -92),
            new("us-me", "Maine", 45.3, -69.2), new("us-ms", "Mississippi", 32.7, -89.7), new("us-mt", "Montana", 47, -109.6), new("us-ne", "Nebraska", 41.5, -99.8), new("us-nh", "New Hampshire", 43.7, -71.6),
            new("us-nm", "New Mexico", 34.4, -106.1), new("us-nd", "North Dakota", 47.5, -100.5), new("us-ri", "Rhode Island", 41.7, -71.5), new("us-sc", "South Carolina", 33.9, -80.9), new("us-sd", "South Dakota", 44.4, -100.2),
            new("us-vt", "Vermont", 44, -72.7), new("us-wv", "West Virginia", 38.6, -80.6), new("us-wy", "Wyoming", 43, -107.6)
        ]),
        new("ca", "Canada", "CA", .15, .06, [new("ca", "Canada", 58, -100, 63, 3, 6)]),
        new("latin-america", "Latin America", "LA", .25, .84,
        [
            new("br", "Brazil", -10, -52, 216, 19, 41), new("pe", "Peru", -10, -84, 52, 4, 5), new("cl", "Chile", -33, -76, 67, 3, 5), new("ar", "Argentina", -38, -58, 44, 2, 5), new("co", "Colombia", 3, -72, 19, 0, 3),
            new("mx", "Mexico", 23, -106, 30, 1, 1), new("bo", "Bolivia", -18, -64, 3, 0, 0), new("cr", "Costa Rica", 10, -84, 2, 0, 0), new("uy", "Uruguay", -34, -54, 2, 0, 0), new("sv", "El Salvador", 14, -92, 1, 0, 0),
            new("ni", "Nicaragua", 12, -86, 1, 0, 0), new("hn", "Honduras", 15, -86, 1, 0, 0)
        ]),
        new("europe", "Europe", "EU", .51, .18,
        [
            new("es", "Spain", 39, -8, 90, 3, 15), new("fr", "France", 46, -2, 88, 4, 15), new("nl", "Netherlands", 54, 4, 52, 2, 9), new("it", "Italy", 41, 12, 38, 3, 4), new("de", "Germany", 51, 11, 32, 3, 4),
            new("fi", "Finland", 64, 27, 14, 1, 4), new("ch", "Switzerland", 46, 8, 20, 2, 2), new("ua", "Ukraine", 49, 32, 11, 2, 5), new("is", "Iceland", 66, -20, 9, 0, 4), new("gb", "United Kingdom", 55, -5, 26, 1, 2),
            new("dk", "Denmark", 57, 9, 6, 1, 3), new("pl", "Poland", 53, 20, 10, 2, 1), new("ru", "Russia", 62, 70, 8, 0, 1), new("ro", "Romania", 45, 26, 6, 1, 2), new("cz", "Czech Republic", 49, 16, 11, 0, 2),
            new("bg", "Bulgaria", 42, 25, 1, 0, 1), new("be", "Belgium", 50, 3, 4, 0, 0), new("gr", "Greece", 38, 22, 3, 0, 0), new("se", "Sweden", 62, 16, 1, 0, 0), new("pt", "Portugal", 38, -12, 1, 0, 0)
        ]),
        new("middle-east-and-africa", "Middle East and Africa", "MA", .56, .66,
        [
            new("dz", "Algeria", 27, 2, 12, 3, 4), new("eg", "Egypt", 25, 30, 10, 3, 4), new("bh", "Bahrain", 26, 50, 9, 0, 3), new("om", "Oman", 20, 56, 4, 1, 1), new("il", "Israel", 32, 35, 7, 1, 0), new("ye", "Yemen", 14, 46, 2, 0, 1),
            new("zm", "Zambia", -14, 28, 2, 1, 0), new("gh", "Ghana", 6, -2, 1, 0, 0), new("sa", "Saudi Arabia", 22, 44, 1, 0, 0)
        ]),
        new("asia", "Asia", "AS", .85, .34,
        [
            new("id", "Indonesia", -4, 112, 77, 1, 4), new("np", "Nepal", 28, 84, 17, 1, 4), new("vn", "Vietnam", 17, 110, 42, 0, 6), new("kr", "Korea", 37, 130, 23, 4, 3), new("kh", "Cambodia", 9, 105, 9, 0, 3),
            new("tw", "Taiwan", 24, 122, 7, 1, 2), new("my", "Malaysia", 5, 101, 7, 0, 4), new("ph", "Philippines", 12, 128, 16, 1, 0), new("pk", "Pakistan", 31, 70, 2, 0, 2), new("sg", "Singapore", 0, 104, 7, 0, 1),
            new("cn", "China", 36, 104, 5, 0, 0), new("th", "Thailand", 13, 100, 9, 0, 0), new("la", "Laos", 19, 102, 3, 1, 0), new("mn", "Mongolia", 47, 104, 1, 0, 0), new("kp", "North Korea", 42, 128, 4, 0, 0),
            new("jp", "Japan", 37, 140, 3, 0, 0), new("kz", "Kazakhstan", 48, 68, 1, 0, 0), new("in", "India", 21, 78, 1, 0, 0), new("hk", "Hongkong", 22, 114, 1, 0, 0)
        ]),
        new("oceania", "Oceania", "OC", .85, .86, [new("au", "Australia", -26, 136, 44, 6, 6), new("nz", "New Zealand", -42, 176, 49, 6, 3), new("ws", "Samoa", -14, 188, 7, 1, 3), new("fj", "Fiji", -20, 178, 2, 0, 0)]),
        new("un", "United Nations", "UN", .55, .97, [new("un", "United Nations", 0, 0, 2, 0, 0)])
    ];

    private static readonly Group[] Groups =
    [
        new("Arrow Theory", 88, 9, 13, true, "fr:10 ca:14 nl:4 nz:9 kr:3 us-ca:1 us-ny:1 us-fl:4 us-ma:4 us-mi:1 us-wa:2 us-nj:1 us-tx:2 us-co:1 us-or:1 us-mo:1 us-mn:1 us-in:1 us-va:1 us-wi:1 us-notset:25"),
        new("Step Society", 108, 8, 18, true, "br:35 es:9 ca:13 nz:5 au:6 us-ca:2 us-il:1 us-ny:4 us-ma:4 us-mi:1 us-wa:2 us-tx:1 us-tn:1 us-md:1 us-in:1 us-oh:1 us-al:1 us-nc:1 us-notset:19"),
        new("Night Shift Pads", 12, 2, 2, true, "us-il:1 us-mi:1 us-wa:1 us-or:1 us-mo:1 us-mn:1 us-notset:6"), new("Four Friends One Pad", 4, 1, 1, true, "us-wa:1 us-notset:3"),
        new("Pump do Nordeste", 44, 10, 17, false, "br:36"), new("Dos Pies", 6, 1, 0, false, "pe:4 ar:2"), new("Union Station Pads", 22, 4, 2, false, "us-ca:1 us-il:1 us-fl:2 us-wa:1 us-co:1 us-in:1 us-ut:1 us-notset:9"),
        new("North Coast Pumpers", 36, 2, 6, false, "ca:6 us-ca:3 us-ny:1 us-ma:1 us-mi:1 us-nj:1 us-co:2 us-notset:14"), new("Litoral Pump Crew", 38, 7, 9, false, "br:33"), new("Half Double Society", 15, 3, 4, false, "br:8 fr:1 us-ma:1 us-wa:1 us-nc:1 us-notset:2")
    ];

    public static readonly IReadOnlyList<LightPlace> Week = Places();

    public static readonly LightCommunity Everybody = Everywhere();

    public static readonly IReadOnlyList<LightCommunity> Communities = Around();

    public static readonly IReadOnlyList<LightPlace> EveryState = Places(rows: WithEveryStatePeopled());

    public static readonly IReadOnlyList<LightPlace> FirstDay = Places(rows: [new(NotSet, "Not set", 0, 0, 224, 18, 36), .. World[0].Rows.Where(row => row.Key != NotSet).Select(row => row with { Lights = 0, Bright = 0, Lit = 0 })]);

    public static IReadOnlyList<LightPlace> Places(SampleStat stat = SampleStat.Played, int? ago = null, string? home = null, Row[]? rows = null) => World.Select(region =>
    {
        var inside = (region.Key == UnitedStates && rows != null ? rows : region.Rows).Select(row => PlaceOf(row, stat, ago, home)).ToArray();
        if (region.Rows.Length == 1) return inside[0] with { Letters = region.Letters, Across = region.Across, Down = region.Down };
        var amount = region.Rows.Sum(row => Did(row, stat, ago).Amount);
        return new LightPlace(region.Key, region.Name, region.Letters, region.Across, region.Down)
        {
            About = Members(inside.Sum(place => place.Lights)), Figure = FigureOf(stat, amount), Said = SaidOf(stat, amount, ago), Yours = inside.Any(place => place.Yours != null) ? region.Key == UnitedStates ? "your country" : "your region" : null, Inside = inside, HasStates = region.Key == UnitedStates
        };
    }).ToArray();

    public static LightCommunity Everywhere(SampleStat stat = SampleStat.Played, int? ago = null)
    {
        var amount = AllOver(stat, ago);
        return new LightCommunity("world", "World") { About = "1,440 members", Figure = FigureOf(stat, amount), Said = SaidOf(stat, amount, ago) };
    }

    public static IReadOnlyList<LightCommunity> Around(SampleStat stat = SampleStat.Played, int? ago = null) => Groups.Select(group =>
    {
        var (bright, lit, amount) = Did(new Row(group.Name, group.Name, 0, 0, group.Lights, group.Bright, group.Lit), stat, ago);
        return new LightCommunity(group.Name, group.Name)
        {
            About = Members(group.Lights), Lights = group.Lights, Bright = bright, Lit = lit, Figure = FigureOf(stat, amount), Said = SaidOf(stat, amount, ago), Yours = group.IsYours ? "you’re in it" : null, From = $"{{0}} from {group.Name}",
            Homes = group.Homes.Split(' ').Select(home => home.Split(':')).ToDictionary(home => home[0], home => int.Parse(home[1]))
        };
    }).ToArray();

    public static IReadOnlyList<Choice<SampleStat>> On(int? ago) => Enum.GetValues<SampleStat>().Select(stat => new Choice<SampleStat>(stat, WordsOf(stat, AllOver(stat, ago))) { Figure = FigureOf(stat, AllOver(stat, ago)) }).ToArray();

    public static IReadOnlyList<DayBar> Days(SampleStat stat) => Enumerable.Range(0, Weeks).Reverse().Select(ago => new DayBar(AllOver(stat, ago), stat == SampleStat.Played ? $"{AllOver(stat, ago):N0} players" : $"{FigureOf(stat, AllOver(stat, ago)) ?? "no"} {WordsOf(stat, AllOver(stat, ago))}")).ToArray();

    public static string NameOf(string? key) => key == null ? Never : key == Everybody.Key ? Everybody.Name : Week.Concat(Week.SelectMany(place => place.Inside)).FirstOrDefault(place => place.Key == key)?.Name ?? key;

    private static double AllOver(SampleStat stat, int? ago) => World.SelectMany(region => region.Rows).Sum(row => Did(row, stat, ago).Amount);

    private static LightPlace PlaceOf(Row row, SampleStat stat, int? ago, string? home)
    {
        var (bright, lit, amount) = Did(row, stat, ago);
        return new LightPlace(row.Key, row.Name, row.Key[^2..].ToUpperInvariant(), (row.East + 180) / 370, (90 - row.North) / 180)
        {
            About = Members(row.Lights), Lights = row.Lights, Bright = bright, Lit = lit, Figure = FigureOf(stat, amount), Said = SaidOf(stat, amount, ago), Yours = row.Key != home ? null : row.Key.StartsWith("us-", StringComparison.Ordinal) ? "your state" : "your country", IsNotSet = row.Key == NotSet
        };
    }

    private static (int Bright, int Lit, double Amount) Did(Row row, SampleStat stat, int? ago)
    {
        var (_, _, share, each) = Stats[stat];
        if (stat == SampleStat.Played && ago == null) return (row.Bright, row.Lit, row.Bright + row.Lit);
        var week = (row.Bright + row.Lit) * share;
        var people = ago == null ? (int)Math.Round(week) : Math.Min(row.Lights, (int)Math.Round(week * (.12 + .4 * Chance(row.Key, stat, ago.Value))));
        var bright = ago == null ? (int)(row.Bright * share) : people;
        return (bright, ago == null ? people - bright : Math.Min(row.Lights - bright, (int)Math.Round(week * .6)), Math.Round(people * each));
    }

    private static double Chance(string key, SampleStat stat, int ago) => key.Sum(letter => letter * 31 + 7) * (ago + 3 + (int)stat) % 97 / 97.0;

    private static Row[] WithEveryStatePeopled() => World[0].Rows.Select((row, at) => row.Key == NotSet ? row : row with { Lights = 2 + row.Lights + at * 5 % 9, Bright = at % 3 == 0 ? 1 : 0, Lit = 1 + at % 4 }).ToArray();

    private static string Members(int many) => many == 1 ? "1 member" : $"{many:N0} members";

    private static string? FigureOf(SampleStat stat, double amount) => amount < 1 ? null : stat == SampleStat.Played ? $"{amount:N0}" : $"+{amount:N0}";

    private static string WordsOf(SampleStat stat, double amount) => Math.Abs(amount - 1) < .5 ? Stats[stat].One : Stats[stat].Many;

    private static string SaidOf(SampleStat stat, double amount, int? ago) => $"{FigureOf(stat, amount) ?? (stat == SampleStat.Played ? Never : "no")} {WordsOf(stat, amount)} {(ago == null ? "in the last 7 days" : "that day")}";

    public sealed record Row(string Key, string Name, double North, double East, int Lights = 0, int Bright = 0, int Lit = 0);

    private sealed record Region(string Key, string Name, string Letters, double Across, double Down, Row[] Rows);

    private sealed record Group(string Name, int Lights, int Bright, int Lit, bool IsYours, string Homes);
}
