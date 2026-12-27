namespace ScoreTracker.SharedKernel.Models;

public enum PlaceKind
{
    Country,
    BigRegion,
    State
}

public sealed record Place(string Name, PlaceKind Kind, string? BigRegion, double X, double Y)
{
    public bool IsCountry => Kind == PlaceKind.Country;
}
