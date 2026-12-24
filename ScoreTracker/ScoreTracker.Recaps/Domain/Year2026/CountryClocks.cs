using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class CountryClocks
{
    public static readonly IReadOnlyDictionary<Name, double> HoursAheadOfUtc = new (double Hours, Name[] Countries)[]
    {
        (-6, new Name[]
        {
            "Canada", "Costa Rica", "El Salvador", "Guatemala", "Honduras", "Mexico", "Nicaragua",
            "United States of America"
        }),
        (-5, new Name[] { "Colombia", "Jamaica", "Peru" }),
        (-4, new Name[] { "Bolivia", "Dominican Republic" }),
        (-3, new Name[] { "Argentina", "Brazil", "Chile", "Uruguay" }),
        (0, new Name[] { "Côte d’Ivoire", "Ghana", "Guinea", "Iceland" }),
        (1, new Name[] { "Algeria", "Ireland", "Morocco", "Nigeria", "Portugal", "Scotland", "United Kingdom" }),
        (2, new Name[]
        {
            "Austria", "Belgium", "Czech Republic", "Denmark", "France", "Germany", "Hungary", "Italy", "Malawi",
            "Netherlands", "Poland", "South Africa", "Spain", "Sweden", "Switzerland", "Zambia"
        }),
        (3, new Name[]
        {
            "Bahrain", "Bulgaria", "Egypt", "Ethiopia", "Finland", "Greece", "Israel", "Jordan", "Kenya", "Kuwait",
            "Romania", "Saudi Arabia", "Tanzania", "Ukraine", "Yemen"
        }),
        (3.5, new Name[] { "Iran" }),
        (4, new Name[] { "Oman" }),
        (5, new Name[] { "Kazakhstan", "Maldives", "Pakistan", "Russia", "Uzbekistan" }),
        (5.5, new Name[] { "India", "Nepal", "Sri Lanka" }),
        (6, new Name[] { "Bangladesh", "Bhutan" }),
        (6.5, new Name[] { "Myanmar" }),
        (7, new Name[] { "Cambodia", "Indonesia", "Laos", "Thailand", "Vietnam" }),
        (8, new Name[] { "China", "Hongkong", "Malaysia", "Mongolia", "Philippines", "Singapore", "Taiwan" }),
        (9, new Name[] { "Japan", "Korea", "North Korea" }),
        (10, new Name[] { "Australia", "Papua New Guinea" }),
        (12, new Name[] { "Fiji", "New Zealand" }),
        (13, new Name[] { "Samoa" })
    }.SelectMany(clock => clock.Countries.Select(country => (country, clock.Hours)))
        .ToDictionary(clock => clock.country, clock => clock.Hours);
}
