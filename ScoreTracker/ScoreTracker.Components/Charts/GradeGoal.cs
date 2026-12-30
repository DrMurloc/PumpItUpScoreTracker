using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

[Says("One thing to aim for: a grade, a player, or with neither of the two a Perfect Game. The page fills it.")]
public sealed record GradeGoal(
    [property: Says("What’s picked, a word of the page’s own: “SSS”.")] string Id,
    [property: Says("The score it takes.")] int Score)
{
    [Says("The grade.")]
    public PhoenixLetterGrade? Grade { get; init; }

    [Says("A player to pass. Their face stands in the row.")]
    public PlayerCard? Player { get; init; }

    [Says("`Rival` or `Community`: the ring around the face.")]
    public PlayerMark Mark { get; init; }

    [Says("How many Greats fewer it takes, or on a chart that isn’t passed how many a run may have. Leave it out where nobody knows the chart’s number of notes: then the points say it.")]
    public int? Greats { get; init; }

    [Says("What else would bring the points by itself.")]
    public GreatsInstead? Instead { get; init; }

    [Says("The PUMBILITY it would add. Nothing shows for none.")]
    public decimal? Gain { get; init; }

    [Says("The place it would bring.")]
    public Standing? Place { get; init; }
}

[Says("Other judgments of the reader’s best that would make up the points too: “or 2 of your 3 Misses”.")]
public sealed record GreatsInstead(
    [property: Says("`Miss` or `Good`.")] Judgment Of,
    [property: Says("How many of them it takes.")] int Need,
    [property: Says("How many there are.")] int Have);
