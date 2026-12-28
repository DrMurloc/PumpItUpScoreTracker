using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Models;

public static class Places
{
    public const string UnitedStates = "United States of America";
    public const string UnitedStatesOnThePages = "United States";
    public const string LatinAmerica = "Latin America";
    public const string Europe = "Europe";
    public const string MiddleEastAndAfrica = "Middle East and Africa";
    public const string Asia = "Asia";
    public const string Oceania = "Oceania";

    private const string UntilLive = " (Region)";

    public static readonly IReadOnlyList<UsState> States =
    [
        new("AL", "Alabama"),
        new("AK", "Alaska"),
        new("AZ", "Arizona"),
        new("AR", "Arkansas"),
        new("CA", "California"),
        new("CO", "Colorado"),
        new("CT", "Connecticut"),
        new("DE", "Delaware"),
        new("DC", "District of Columbia"),
        new("FL", "Florida"),
        new("GA", "Georgia"),
        new("HI", "Hawaii"),
        new("ID", "Idaho"),
        new("IL", "Illinois"),
        new("IN", "Indiana"),
        new("IA", "Iowa"),
        new("KS", "Kansas"),
        new("KY", "Kentucky"),
        new("LA", "Louisiana"),
        new("ME", "Maine"),
        new("MD", "Maryland"),
        new("MA", "Massachusetts"),
        new("MI", "Michigan"),
        new("MN", "Minnesota"),
        new("MS", "Mississippi"),
        new("MO", "Missouri"),
        new("MT", "Montana"),
        new("NE", "Nebraska"),
        new("NV", "Nevada"),
        new("NH", "New Hampshire"),
        new("NJ", "New Jersey"),
        new("NM", "New Mexico"),
        new("NY", "New York"),
        new("NC", "North Carolina"),
        new("ND", "North Dakota"),
        new("OH", "Ohio"),
        new("OK", "Oklahoma"),
        new("OR", "Oregon"),
        new("PA", "Pennsylvania"),
        new("RI", "Rhode Island"),
        new("SC", "South Carolina"),
        new("SD", "South Dakota"),
        new("TN", "Tennessee"),
        new("TX", "Texas"),
        new("UT", "Utah"),
        new("VT", "Vermont"),
        new("VA", "Virginia"),
        new("WA", "Washington"),
        new("WV", "West Virginia"),
        new("WI", "Wisconsin"),
        new("WY", "Wyoming")
    ];

    public static readonly IReadOnlyList<Place> All =
    [
        new(LatinAmerica, PlaceKind.BigRegion, null, .25, .84),
        new(Europe, PlaceKind.BigRegion, null, .51, .18),
        new(MiddleEastAndAfrica, PlaceKind.BigRegion, null, .56, .66),
        new(Asia, PlaceKind.BigRegion, null, .85, .34),
        new(Oceania, PlaceKind.BigRegion, null, .85, .86),
        new(UnitedStates, PlaceKind.Country, null, .17, .36),
        new("Canada", PlaceKind.Country, null, .15, .06),
        new("United Nations", PlaceKind.Country, null, .55, .97),
        Country("Argentina", LatinAmerica, -38, -58),
        Country("Bolivia", LatinAmerica, -18, -64),
        Country("Brazil", LatinAmerica, -10, -52),
        Country("Chile", LatinAmerica, -33, -76),
        Country("Colombia", LatinAmerica, 3, -72),
        Country("Costa Rica", LatinAmerica, 10, -84),
        Country("Dominican Republic", LatinAmerica, 19, -70),
        Country("El Salvador", LatinAmerica, 14, -92),
        Country("Guatemala", LatinAmerica, 16, -91),
        Country("Honduras", LatinAmerica, 15, -86),
        Country("Jamaica", LatinAmerica, 18, -77),
        Country("Mexico", LatinAmerica, 23, -106),
        Country("Nicaragua", LatinAmerica, 12, -86),
        Country("Peru", LatinAmerica, -10, -84),
        Country("Uruguay", LatinAmerica, -34, -54),
        Country("Austria", Europe, 47, 14),
        Country("Belgium", Europe, 50, 3),
        Country("Bulgaria", Europe, 42, 25),
        Country("Czech Republic", Europe, 49, 16),
        Country("Denmark", Europe, 57, 9),
        Country("Finland", Europe, 64, 27),
        Country("France", Europe, 46, -2),
        Country("Germany", Europe, 51, 11),
        Country("Greece", Europe, 38, 22),
        Country("Hungary", Europe, 47, 19),
        Country("Iceland", Europe, 66, -20),
        Country("Ireland", Europe, 53, -9),
        Country("Italy", Europe, 41, 12),
        Country("Netherlands", Europe, 54, 4),
        Country("Poland", Europe, 53, 20),
        Country("Portugal", Europe, 38, -12),
        Country("Romania", Europe, 45, 26),
        Country("Russia", Europe, 62, 70),
        Country("Scotland", Europe, 57, -6),
        Country("Spain", Europe, 39, -8),
        Country("Sweden", Europe, 62, 16),
        Country("Switzerland", Europe, 46, 8),
        Country("Ukraine", Europe, 49, 32),
        Country("United Kingdom", Europe, 55, -5),
        Country("Algeria", MiddleEastAndAfrica, 27, 2),
        Country("Bahrain", MiddleEastAndAfrica, 26, 50),
        Country("Côte d’Ivoire", MiddleEastAndAfrica, 7, -6),
        Country("Egypt", MiddleEastAndAfrica, 25, 30),
        Country("Ethiopia", MiddleEastAndAfrica, 9, 40),
        Country("Ghana", MiddleEastAndAfrica, 6, -2),
        Country("Guinea", MiddleEastAndAfrica, 10, -10),
        Country("Iran", MiddleEastAndAfrica, 32, 54),
        Country("Israel", MiddleEastAndAfrica, 32, 35),
        Country("Jordan", MiddleEastAndAfrica, 31, 37),
        Country("Kenya", MiddleEastAndAfrica, 0, 38),
        Country("Kuwait", MiddleEastAndAfrica, 29, 48),
        Country("Malawi", MiddleEastAndAfrica, -13, 34),
        Country("Morocco", MiddleEastAndAfrica, 32, -7),
        Country("Nigeria", MiddleEastAndAfrica, 9, 8),
        Country("Oman", MiddleEastAndAfrica, 20, 56),
        Country("Saudi Arabia", MiddleEastAndAfrica, 22, 44),
        Country("South Africa", MiddleEastAndAfrica, -29, 24),
        Country("Tanzania", MiddleEastAndAfrica, -6, 35),
        Country("Yemen", MiddleEastAndAfrica, 14, 46),
        Country("Zambia", MiddleEastAndAfrica, -14, 28),
        Country("Bangladesh", Asia, 24, 90),
        Country("Bhutan", Asia, 27, 90),
        Country("Cambodia", Asia, 9, 105),
        Country("China", Asia, 36, 104),
        Country("Hongkong", Asia, 22, 114),
        Country("India", Asia, 21, 78),
        Country("Indonesia", Asia, -4, 112),
        Country("Japan", Asia, 37, 140),
        Country("Kazakhstan", Asia, 48, 68),
        Country("Korea", Asia, 37, 130),
        Country("Laos", Asia, 19, 102),
        Country("Malaysia", Asia, 5, 101),
        Country("Maldives", Asia, 3, 73),
        Country("Mongolia", Asia, 47, 104),
        Country("Myanmar", Asia, 21, 96),
        Country("Nepal", Asia, 28, 84),
        Country("North Korea", Asia, 42, 128),
        Country("Pakistan", Asia, 31, 70),
        Country("Philippines", Asia, 12, 128),
        Country("Singapore", Asia, 0, 104),
        Country("Sri Lanka", Asia, 7, 81),
        Country("Taiwan", Asia, 24, 122),
        Country("Thailand", Asia, 13, 100),
        Country("Uzbekistan", Asia, 41, 64),
        Country("Vietnam", Asia, 17, 110),
        Country("Australia", Oceania, -26, 136),
        Country("Fiji", Oceania, -20, 178),
        Country("New Zealand", Oceania, -42, 176),
        Country("Papua New Guinea", Oceania, -6, 146),
        Country("Samoa", Oceania, -14, 188),
        State("AL", 32.8, -86.8),
        State("AK", 64, -152),
        State("AZ", 34.3, -111.7),
        State("AR", 34.8, -92.4),
        State("CA", 37, -119.5),
        State("CO", 39, -105.5),
        State("CT", 41.6, -72.7),
        State("DE", 39, -75.5),
        State("DC", 38.9, -77),
        State("FL", 28, -81.7),
        State("GA", 32.7, -83.4),
        State("HI", 20.5, -157),
        State("ID", 44.3, -114.5),
        State("IL", 40, -89.2),
        State("IN", 39.9, -86.2),
        State("IA", 42, -93.5),
        State("KS", 38.5, -98.4),
        State("KY", 37.5, -85.3),
        State("LA", 31, -92),
        State("ME", 45.3, -69.2),
        State("MD", 39, -76.7),
        State("MA", 42.3, -71.8),
        State("MI", 44, -84.7),
        State("MN", 46.3, -94.3),
        State("MS", 32.7, -89.7),
        State("MO", 38.4, -92.5),
        State("MT", 47, -109.6),
        State("NE", 41.5, -99.8),
        State("NV", 39.3, -116.6),
        State("NH", 43.7, -71.6),
        State("NJ", 40.1, -74.6),
        State("NM", 34.4, -106.1),
        State("NY", 42.9, -75.5),
        State("NC", 35.5, -79.4),
        State("ND", 47.5, -100.5),
        State("OH", 40.3, -82.8),
        State("OK", 35.6, -97.5),
        State("OR", 43.9, -120.5),
        State("PA", 40.9, -77.8),
        State("RI", 41.7, -71.5),
        State("SC", 33.9, -80.9),
        State("SD", 44.4, -100.2),
        State("TN", 35.8, -86.4),
        State("TX", 31.5, -99.3),
        State("UT", 39.3, -111.7),
        State("VT", 44, -72.7),
        State("VA", 37.5, -78.8),
        State("WA", 47.4, -120.4),
        State("WV", 38.6, -80.6),
        State("WI", 44.6, -89.9),
        State("WY", 43, -107.6)
    ];

    public static readonly IReadOnlyList<string> Names =
        All.Select(place => place.Name).Append(UnitedStatesOnThePages).ToArray();

    private static readonly IReadOnlyDictionary<string, Place> ByName =
        All.ToDictionary(place => place.Name, StringComparer.OrdinalIgnoreCase);

    public static Place? Named(string name)
    {
        return ByName.GetValueOrDefault(name);
    }

    public static Place? Of(string communityName, bool isRegional)
    {
        if (!isRegional) return null;
        return Named(communityName.EndsWith(UntilLive, StringComparison.OrdinalIgnoreCase)
            ? communityName[..^UntilLive.Length]
            : communityName);
    }

    public static string NameUntilLive(string place)
    {
        return place + UntilLive;
    }

    public static IReadOnlyList<string> LivedIn(string? country, UsState? state)
    {
        return new[] { country, country == null ? null : Named(country)?.BigRegion, state?.Name }
            .OfType<string>().ToArray();
    }

    private static Place Country(string name, string bigRegion, double latitude, double longitude)
    {
        return new Place(name, PlaceKind.Country, bigRegion, Across(longitude), Down(latitude));
    }

    private static Place State(string code, double latitude, double longitude)
    {
        return new Place(UsState.From(code).Name, PlaceKind.State, null, Across(longitude), Down(latitude));
    }

    private static double Across(double longitude)
    {
        return (longitude + 170) / 360;
    }

    private static double Down(double latitude)
    {
        return (90 - latitude) / 180;
    }
}
