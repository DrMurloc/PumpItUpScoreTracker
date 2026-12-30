using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Components;

[Says("What a play came to. The result is a plate, `ScoreResult.Broken` or neither, so a broken play can’t have a plate. Where only that is known, it’s `ScoreEntry.Passed` or `ScoreEntry.Broken`.")]
public sealed record ScoreEntry
{
    public static readonly ScoreEntry Passed = new(default(ScoreResult));
    public static readonly ScoreEntry Broken = new(ScoreResult.Broken);

    public ScoreEntry(PhoenixScore number, ScoreResult result = default)
        : this(number, null, number == PhoenixScore.Max && !result.IsBroken ? PhoenixPlate.PerfectGame : result, null)
    {
    }

    public ScoreEntry(PhoenixLetterGrade grade, ScoreResult result = default)
        : this(null, grade, result, null)
    {
    }

    public ScoreEntry(XXLetterGrade grade, XXScore? number = null, bool isBroken = false)
        : this(number, Enum.Parse<PhoenixLetterGrade>(grade.ToString()), isBroken ? ScoreResult.Broken : default, null)
    {
    }

    public ScoreEntry(ScoreResult result)
        : this(null, null, result, null)
    {
    }

    public ScoreEntry(StageEnd end)
        : this(null, null, ScoreResult.Broken, end)
    {
    }

    private ScoreEntry(int? number, PhoenixLetterGrade? grade, ScoreResult result, StageEnd? end)
    {
        Number = number;
        Grade = grade;
        Result = result;
        End = end;
    }

    [Says("Missing when nobody typed it. 1,000,000 is always a Perfect Game, typed or not. Broken stays Broken.")]
    public int? Number { get; }

    [Says("Where the number is missing, and always on XX: there it’s the letter somebody typed.")]
    public PhoenixLetterGrade? Grade { get; }

    [Says("A plate, `Broken` or neither.")]
    public ScoreResult Result { get; }

    [Says("For a play that ended early. Then there’s nothing else.")]
    public StageEnd? End { get; }
}
