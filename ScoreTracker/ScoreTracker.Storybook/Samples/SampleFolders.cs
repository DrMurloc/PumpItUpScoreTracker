using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public static class SampleFolders
{
    public static readonly SampleFolder S20 = new(20, 96, (PhoenixLetterGrade.SSSPlus, 4), (PhoenixLetterGrade.SSS, 12), (PhoenixLetterGrade.SSPlus, 21), (PhoenixLetterGrade.SS, 24), (PhoenixLetterGrade.SPlus, 15), (PhoenixLetterGrade.S, 11), (PhoenixLetterGrade.AAAPlus, 9));

    public static readonly SampleFolder S21 = new(21, 84, (PhoenixLetterGrade.SSS, 3), (PhoenixLetterGrade.SSPlus, 5), (PhoenixLetterGrade.SS, 4), (PhoenixLetterGrade.SPlus, 8), (PhoenixLetterGrade.S, 13), (PhoenixLetterGrade.AAAPlus, 17), (PhoenixLetterGrade.AAA, 12), (PhoenixLetterGrade.AAPlus, 8), (PhoenixLetterGrade.AA, 6));

    public static readonly SampleFolder S22 = new(22, 73, (PhoenixLetterGrade.SSPlus, 1), (PhoenixLetterGrade.SPlus, 1), (PhoenixLetterGrade.S, 2), (PhoenixLetterGrade.AAAPlus, 9), (PhoenixLetterGrade.AAA, 12), (PhoenixLetterGrade.AAPlus, 13), (PhoenixLetterGrade.AA, 11), (PhoenixLetterGrade.APlus, 6), (PhoenixLetterGrade.A, 2));

    public static readonly SampleFolder S23 = new(23, 58, (PhoenixLetterGrade.AAPlus, 3), (PhoenixLetterGrade.AA, 9), (PhoenixLetterGrade.APlus, 11), (PhoenixLetterGrade.A, 7));

    public static readonly SampleFolder S24 = new(24, 37, (PhoenixLetterGrade.AA, 1), (PhoenixLetterGrade.APlus, 4), (PhoenixLetterGrade.A, 6));

    public static readonly SampleFolder S25 = new(25, 17, (PhoenixLetterGrade.A, 3));

    public static readonly SampleFolder S26 = new(26, 6, (PhoenixLetterGrade.A, 1));
}

public sealed record SampleFolder(int Level, int Charts, IReadOnlyDictionary<PhoenixLetterGrade, int> Grades)
{
    public SampleFolder(int level, int charts, params (PhoenixLetterGrade Grade, int Count)[] grades) : this(level, charts, grades.ToDictionary(part => part.Grade, part => part.Count))
    {
    }
}
