namespace ScoreTracker.SharedKernel.Models;

public readonly record struct ScoreContribution(double Base, double FromGrade, double FromPlate)
{
    public double Total => Base + FromGrade + FromPlate;

    public static ScoreContribution operator +(ScoreContribution a, ScoreContribution b) =>
        new(a.Base + b.Base, a.FromGrade + b.FromGrade, a.FromPlate + b.FromPlate);
}
