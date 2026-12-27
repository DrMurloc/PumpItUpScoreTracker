using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.CommunityMap;

public sealed record CityClock(string City, string Zone);

public static class PlaceSigns
{
    private const string ShortUnitedStates = "United States";

    private static readonly IReadOnlyDictionary<string, string> BigRegions = new Dictionary<string, string>
    {
        [Places.LatinAmerica] = "LA",
        [Places.Europe] = "EU",
        [Places.MiddleEastAndAfrica] = "ME",
        [Places.Asia] = "AS",
        [Places.Oceania] = "OC"
    };

    private static readonly IReadOnlyDictionary<string, (string Letters, CityClock? Clock)> Countries =
        new Dictionary<string, (string, CityClock?)>
        {
            [Places.UnitedStates] = ("US", new("New York", "America/New_York")),
            ["Canada"] = ("CA", new("Toronto", "America/Toronto")),
            ["United Nations"] = ("UN", null),
            ["Argentina"] = ("AR", new("Buenos Aires", "America/Argentina/Buenos_Aires")),
            ["Bolivia"] = ("BO", new("La Paz", "America/La_Paz")),
            ["Brazil"] = ("BR", new("São Paulo", "America/Sao_Paulo")),
            ["Chile"] = ("CL", new("Santiago", "America/Santiago")),
            ["Colombia"] = ("CO", new("Bogotá", "America/Bogota")),
            ["Costa Rica"] = ("CR", new("San José", "America/Costa_Rica")),
            ["Dominican Republic"] = ("DO", new("Santo Domingo", "America/Santo_Domingo")),
            ["El Salvador"] = ("SV", new("San Salvador", "America/El_Salvador")),
            ["Guatemala"] = ("GT", new("Guatemala City", "America/Guatemala")),
            ["Honduras"] = ("HN", new("Tegucigalpa", "America/Tegucigalpa")),
            ["Jamaica"] = ("JM", new("Kingston", "America/Jamaica")),
            ["Mexico"] = ("MX", new("Mexico City", "America/Mexico_City")),
            ["Nicaragua"] = ("NI", new("Managua", "America/Managua")),
            ["Peru"] = ("PE", new("Lima", "America/Lima")),
            ["Uruguay"] = ("UY", new("Montevideo", "America/Montevideo")),
            ["Austria"] = ("AT", new("Vienna", "Europe/Vienna")),
            ["Belgium"] = ("BE", new("Brussels", "Europe/Brussels")),
            ["Bulgaria"] = ("BG", new("Sofia", "Europe/Sofia")),
            ["Czech Republic"] = ("CZ", new("Prague", "Europe/Prague")),
            ["Denmark"] = ("DK", new("Copenhagen", "Europe/Copenhagen")),
            ["Finland"] = ("FI", new("Helsinki", "Europe/Helsinki")),
            ["France"] = ("FR", new("Paris", "Europe/Paris")),
            ["Germany"] = ("DE", new("Berlin", "Europe/Berlin")),
            ["Greece"] = ("GR", new("Athens", "Europe/Athens")),
            ["Hungary"] = ("HU", new("Budapest", "Europe/Budapest")),
            ["Iceland"] = ("IS", new("Reykjavík", "Atlantic/Reykjavik")),
            ["Ireland"] = ("IE", new("Dublin", "Europe/Dublin")),
            ["Italy"] = ("IT", new("Rome", "Europe/Rome")),
            ["Netherlands"] = ("NL", new("Amsterdam", "Europe/Amsterdam")),
            ["Poland"] = ("PL", new("Warsaw", "Europe/Warsaw")),
            ["Portugal"] = ("PT", new("Lisbon", "Europe/Lisbon")),
            ["Romania"] = ("RO", new("Bucharest", "Europe/Bucharest")),
            ["Russia"] = ("RU", new("Moscow", "Europe/Moscow")),
            ["Scotland"] = ("SX", new("Edinburgh", "Europe/London")),
            ["Spain"] = ("ES", new("Madrid", "Europe/Madrid")),
            ["Sweden"] = ("SE", new("Stockholm", "Europe/Stockholm")),
            ["Switzerland"] = ("CH", new("Zürich", "Europe/Zurich")),
            ["Ukraine"] = ("UA", new("Kyiv", "Europe/Kiev")),
            ["United Kingdom"] = ("GB", new("London", "Europe/London")),
            ["Algeria"] = ("DZ", new("Algiers", "Africa/Algiers")),
            ["Bahrain"] = ("BH", new("Manama", "Asia/Bahrain")),
            ["Côte d’Ivoire"] = ("CI", new("Abidjan", "Africa/Abidjan")),
            ["Egypt"] = ("EG", new("Cairo", "Africa/Cairo")),
            ["Ethiopia"] = ("ET", new("Addis Ababa", "Africa/Addis_Ababa")),
            ["Ghana"] = ("GH", new("Accra", "Africa/Accra")),
            ["Guinea"] = ("GN", new("Conakry", "Africa/Conakry")),
            ["Iran"] = ("IR", new("Tehran", "Asia/Tehran")),
            ["Israel"] = ("IL", new("Tel Aviv", "Asia/Jerusalem")),
            ["Jordan"] = ("JO", new("Amman", "Asia/Amman")),
            ["Kenya"] = ("KE", new("Nairobi", "Africa/Nairobi")),
            ["Kuwait"] = ("KW", new("Kuwait City", "Asia/Kuwait")),
            ["Malawi"] = ("MW", new("Lilongwe", "Africa/Blantyre")),
            ["Morocco"] = ("MA", new("Casablanca", "Africa/Casablanca")),
            ["Nigeria"] = ("NG", new("Lagos", "Africa/Lagos")),
            ["Oman"] = ("OM", new("Muscat", "Asia/Muscat")),
            ["Saudi Arabia"] = ("SA", new("Riyadh", "Asia/Riyadh")),
            ["South Africa"] = ("ZA", new("Johannesburg", "Africa/Johannesburg")),
            ["Tanzania"] = ("TZ", new("Dar es Salaam", "Africa/Dar_es_Salaam")),
            ["Yemen"] = ("YE", new("Sanaa", "Asia/Aden")),
            ["Zambia"] = ("ZM", new("Lusaka", "Africa/Lusaka")),
            ["Bangladesh"] = ("BD", new("Dhaka", "Asia/Dhaka")),
            ["Bhutan"] = ("BT", new("Thimphu", "Asia/Thimphu")),
            ["Cambodia"] = ("KH", new("Phnom Penh", "Asia/Phnom_Penh")),
            ["China"] = ("CN", new("Beijing", "Asia/Shanghai")),
            ["Hongkong"] = ("HK", new("Hongkong", "Asia/Hong_Kong")),
            ["India"] = ("IN", new("Delhi", "Asia/Kolkata")),
            ["Indonesia"] = ("ID", new("Jakarta", "Asia/Jakarta")),
            ["Japan"] = ("JP", new("Tokyo", "Asia/Tokyo")),
            ["Kazakhstan"] = ("KZ", new("Almaty", "Asia/Almaty")),
            ["Korea"] = ("KR", new("Seoul", "Asia/Seoul")),
            ["Laos"] = ("LA", new("Vientiane", "Asia/Vientiane")),
            ["Malaysia"] = ("MY", new("Kuala Lumpur", "Asia/Kuala_Lumpur")),
            ["Maldives"] = ("MV", new("Malé", "Indian/Maldives")),
            ["Mongolia"] = ("MN", new("Ulaanbaatar", "Asia/Ulaanbaatar")),
            ["Myanmar"] = ("MM", new("Yangon", "Asia/Yangon")),
            ["Nepal"] = ("NP", new("Kathmandu", "Asia/Kathmandu")),
            ["North Korea"] = ("KP", new("Pyongyang", "Asia/Pyongyang")),
            ["Pakistan"] = ("PK", new("Karachi", "Asia/Karachi")),
            ["Philippines"] = ("PH", new("Manila", "Asia/Manila")),
            ["Singapore"] = ("SG", new("Singapore", "Asia/Singapore")),
            ["Sri Lanka"] = ("LK", new("Colombo", "Asia/Colombo")),
            ["Taiwan"] = ("TW", new("Taipei", "Asia/Taipei")),
            ["Thailand"] = ("TH", new("Bangkok", "Asia/Bangkok")),
            ["Uzbekistan"] = ("UZ", new("Tashkent", "Asia/Tashkent")),
            ["Vietnam"] = ("VN", new("Hanoi", "Asia/Bangkok")),
            ["Australia"] = ("AU", new("Sydney", "Australia/Sydney")),
            ["Fiji"] = ("FJ", new("Suva", "Pacific/Fiji")),
            ["New Zealand"] = ("NZ", new("Auckland", "Pacific/Auckland")),
            ["Papua New Guinea"] = ("PG", new("Port Moresby", "Pacific/Port_Moresby")),
            ["Samoa"] = ("WS", new("Apia", "Pacific/Apia"))
        };

    private static readonly IReadOnlyDictionary<string, string> States =
        Places.States.ToDictionary(state => state.Name, state => state.Code);

    public static string NameOf(Place place)
    {
        return place.Name == Places.UnitedStates ? ShortUnitedStates : place.Name;
    }

    public static string LettersOf(Place place)
    {
        return place.Kind switch
        {
            PlaceKind.BigRegion => BigRegions[place.Name],
            PlaceKind.State => States[place.Name],
            _ => Countries[place.Name].Letters
        };
    }

    public static CityClock? ClockOf(Place place)
    {
        return place.IsCountry ? Countries[place.Name].Clock : null;
    }
}
