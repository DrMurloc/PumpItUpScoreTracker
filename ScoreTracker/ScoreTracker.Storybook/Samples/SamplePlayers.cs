using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public static class SamplePlayers
{
    private const string Pictures = "https://piuimages.arroweclip.se/";

    private static readonly IReadOnlyDictionary<string, string> FlagsByAnotherName = new Dictionary<string, string> { ["New Zealand"] = "New-Zealand", ["South Korea"] = "Korea", ["United States"] = "United-States-of-America" };

    public static readonly PlayerCard Nightjar = From("United States", "NIGHTJAR", "p2/7e48efd1edbffa7926364726dd92fb01");
    public static readonly PlayerCard Zeromiss = From("South Korea", "ZEROMISS", "p2/0015ee3f24b5766ad193eee77d6e2a4e");
    public static readonly PlayerCard Haneul = From("South Korea", "Haneul", "p2/38be9d13894a90c796c6dba77a72c49d");
    public static readonly PlayerCard OtherHaneul = From("United States", "Haneul");
    public static readonly PlayerCard Twistr = From("Brazil", "TWISTR", "p2/4c8827d805d35224ee1651ded58c24e1");
    public static readonly PlayerCard Neonpad = From("South Korea", "NEONPAD", "p2/6992859b696b2a0e4bd5b607454a5906");
    public static readonly PlayerCard Luzia = From("Brazil", "Luzia", "4f617606e7751b2dc2559d80f09c40bf");
    public static readonly PlayerCard Kaiju7 = From("Indonesia", "KAIJU7", "p2/a3b9583104258d96d9b163d03e749eec") with { IsPrivate = true };
    public static readonly PlayerCard Brackets = From("United States", "BRACKETS", "p2/3dbd4b75cc14a338e2253a708c77a5b8");
    public static readonly PlayerCard Mateo = From("Chile", "Mateo", "p2/5e72ea75748c6c3f010ed856d1614105");
    public static readonly PlayerCard Pepperjack = From("United States", "PEPPERJACK", "p2/759bb6007aa0a3a771c4424f1151a0a6");
    public static readonly PlayerCard Rocio = From("Spain", "Rocío", "p2/a3b9583104258d96d9b163d03e749eec");
    public static readonly PlayerCard Maplebar = From("Canada", "MAPLEBAR", "p2/38be9d13894a90c796c6dba77a72c49d");
    public static readonly PlayerCard Halfdouble = From("United States", "HALFDOUBLE", "eba954f0f25b5f67e1fbd8665c1586ee");
    public static readonly PlayerCard LongestName = From("United States", "TheLongestNameOnTheBoard", "p2/3dbd4b75cc14a338e2253a708c77a5b8");
    public static readonly PlayerCard Padawan = From("Chile", "PADAWAN");
    public static readonly PlayerCard Kiri = From("New Zealand", "Kiri", "p2/59cee2e0df4c4be1d318e986d491cc47");
    public static readonly PlayerCard Otterpop = From("United States", "OTTERPOP", "p2/0f5cbf9469906bbdb4a07deb62d02b4a");
    public static readonly PlayerCard Solene = From("France", "Solène", "p2/0f5cbf9469906bbdb4a07deb62d02b4a");
    public static readonly PlayerCard Wolfgait = From("Germany", "WOLFGAIT", "p2/5e72ea75748c6c3f010ed856d1614105");
    public static readonly PlayerCard Dewi = From("Indonesia", "Dewi", "p2/38be9d13894a90c796c6dba77a72c49d");
    public static readonly PlayerCard Sndboard = From("Canada", "SNDBOARD", "p2/0015ee3f24b5766ad193eee77d6e2a4e");
    public static readonly PlayerCard Narae = From("South Korea", "Narae", "4f617606e7751b2dc2559d80f09c40bf");
    public static readonly PlayerCard Quadrant = From("Brazil", "QUADRANT", "p2/0f5cbf9469906bbdb4a07deb62d02b4a");
    public static readonly PlayerCard Marisol = From("Chile", "Marisol", "p2/a3b9583104258d96d9b163d03e749eec");
    public static readonly PlayerCard Holdtight = From("United States", "HOLDTIGHT", "p2/5e72ea75748c6c3f010ed856d1614105");
    public static readonly PlayerCard Jonas = From("Germany", "Jonas", "p2/759bb6007aa0a3a771c4424f1151a0a6");
    public static readonly PlayerCard Ines = From("Spain", "Ines");
    public static readonly PlayerCard WhoLeft = new("") { HasLeft = true };

    public static readonly IReadOnlyList<string> Faces = new[] { Nightjar, Zeromiss, Haneul, Twistr, Neonpad, Luzia, Kaiju7, Brackets, Mateo, Pepperjack, Halfdouble, Kiri, Otterpop }.Select(player => player.Picture!).ToArray();

    public static string FlagOf(string country) => $"{Pictures}Countries/{FlagsByAnotherName.GetValueOrDefault(country, country)}.png";

    internal static PlayerCard From(string country, string name, string? picture = null) => new(name)
    {
        Picture = picture == null ? null : $"{Pictures}avatars/{picture}.png", Country = country, Flag = FlagOf(country), Href = "#"
    };
}
