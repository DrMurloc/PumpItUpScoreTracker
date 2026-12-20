using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts;

public sealed record FolderProgressDetail(
    string Folder,
    int Tier,
    PhoenixLetterGrade? Grade,
    int? FromTier,
    PhoenixLetterGrade? FromGrade)
{
    private const char Separator = '|';

    public bool TierMoved => FromTier != null;

    public bool GradeMoved => FromGrade != null;

    public bool IsLamp => Tier >= FolderCompletionTier.Lamp;

    public string CompletionText => TierMoved ? $"{FromTier}% → {Tier}%" : $"{Tier}%";

    public string? GradeText => GradeMoved
        ? $"{FromGrade?.GetName()} → {Grade?.GetName()}"
        : Grade?.GetName();

    public string Format() => string.Join(Separator,
        Folder,
        Tier.ToString(),
        Grade?.GetName() ?? string.Empty,
        FromTier?.ToString() ?? string.Empty,
        FromGrade?.GetName() ?? string.Empty);

    public static FolderProgressDetail? TryParse(string? detail)
    {
        if (string.IsNullOrWhiteSpace(detail)) return null;
        var parts = detail.Split(Separator);
        if (parts.Length != 5) return null;
        if (string.IsNullOrWhiteSpace(parts[0])) return null;
        if (!int.TryParse(parts[1], out var tier)) return null;

        int? fromTier = int.TryParse(parts[3], out var parsedFrom) ? parsedFrom : null;
        return new FolderProgressDetail(parts[0], tier, ParseGrade(parts[2]), fromTier, ParseGrade(parts[4]));
    }

    private static PhoenixLetterGrade? ParseGrade(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        foreach (var grade in Enum.GetValues<PhoenixLetterGrade>())
            if (string.Equals(grade.GetName(), value, StringComparison.OrdinalIgnoreCase))
                return grade;
        return null;
    }
}
