using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Infrastructure;

internal static class PlateColumn
{
    public static PhoenixPlate? Read(string? stored)
    {
        return Enum.TryParse<PhoenixPlate>(stored, out var plate) ? plate : null;
    }

    public static string? Write(PhoenixPlate? plate)
    {
        return plate?.ToString();
    }
}
