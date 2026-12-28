using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Components.SessionsPage;

public abstract record Built(double Weight)
{
    public virtual bool HasPast => false;

    public virtual Chart? Names => null;
}

public sealed record BuiltStart(double Weight, PassedFolder Folder, int Passed, int FoldersBegun, IReadOnlyList<Pass> Hardest) : Built(Weight)
{
    public override bool HasPast => true;
}

public sealed record BuiltTitle(double Weight, Ladder Ladder, Rung Rung, double Rating, IReadOnlyList<Rung> InOneGo, IReadOnlyList<Rung> Completed, SkylineSession? Before, int Days, IReadOnlyList<WayStep> Steps) : Built(Weight)
{
    public override bool HasPast => Steps.Count > 1;
}

public sealed record BuiltOtherTitles(double Weight, IReadOnlyList<HeldTitle> RarestFirst, bool StandBesideALadder) : Built(Weight);

public sealed record HeldTitle(Name Title, int Holders);

public sealed record BuiltFirst(double Weight, Pass Pass, Pass Before) : Built(Weight)
{
    public override bool HasPast => true;

    public override Chart Names => Pass.Chart;
}

public sealed record BuiltDebut(double Weight, PassedFolder Folder, int Place, int Passed, int Size) : Built(Weight)
{
    public override bool HasPast => true;

    public override Chart Names => Folder.Passes[Place - 1].Chart;
}

public sealed record BuiltTier(double Weight, PassedFolder Folder, int Tier, int New, int Passed, int Size, IReadOnlyList<WayStep> Steps) : Built(Weight)
{
    public override bool HasPast => Steps.Count > 1;
}

public sealed record BuiltGrades(double Weight, IReadOnlyList<HeldGrade> Folders) : Built(Weight);

public sealed record HeldGrade(PassedFolder Folder, int Tier, int Passed, int Size, IReadOnlyList<(SkylineSession Session, PhoenixLetterGrade Grade)> Path)
{
    public PhoenixLetterGrade Grade => Path[^1].Grade;
}

public sealed record BuiltAfterAFail(double Weight, Chart Chart, IReadOnlyList<KeptPlay> Tries) : Built(Weight)
{
    public override bool HasPast => true;

    public override Chart Names => Chart;
}

public sealed record BuiltStillOpen(double Weight, Chart Chart, IReadOnlyList<KeptPlay> Tries) : Built(Weight)
{
    public override bool HasPast => true;
}

public sealed record BuiltPumbilityLevel(double Weight, Phoenix2PumbilityLevel From, Phoenix2PumbilityLevel To, Move Move, SkylineSession? Before, int Days, IReadOnlyList<WayStep> Steps) : Built(Weight)
{
    public override bool HasPast => Steps.Count > 1;
}

public sealed record BuiltTitleInTheMaking(double Weight, Ladder Ladder, Rung Rung, Move Move, double Was, double Is, SkylineSession? Before, IReadOnlyList<WayStep> Steps) : Built(Weight)
{
    public override bool HasPast => Steps.Count > 1;
}

public sealed record BuiltWholeLevel(double Weight, ChartTypeCategory Type, SkylineNumber Level, IReadOnlyList<WayStep> Steps) : Built(Weight)
{
    public override bool HasPast => Steps.Count > 1;
}

public sealed record BuiltPastPhoenix(double Weight, IReadOnlyList<SessionPlay> FurthestFirst, int PassedElsewhere) : Built(Weight)
{
    public override Chart Names => FurthestFirst[0].Chart;
}

public sealed record BuiltBetterScores(double Weight, IReadOnlyList<SessionPlay> BiggestFirst, DateOnly? Since) : Built(Weight)
{
    public override Chart Names => BiggestFirst[0].Chart;
}

public sealed record BuiltFolder(double Weight, PassedFolder Folder, int New, int Passed, int Size, IReadOnlyList<WayStep> Steps) : Built(Weight)
{
    public override bool HasPast => Steps.Count > 1;

    public override Chart Names => Folder.Passes[Passed - 1].Chart;
}

public sealed record BuiltScore(double Weight, Chart Chart, IReadOnlyList<KeptPlay> Bests, int Now, int By, IReadOnlyList<WayStep> Steps) : Built(Weight)
{
    public KeptPlay FirstPass => Bests[0];

    public override bool HasPast => Steps.Count > 1;

    public override Chart Names => Chart;
}

public sealed record BuiltWeekly(double Weight, IReadOnlyList<WeeklyPlace> BestFirst, IReadOnlyList<WeekEntered> Weeks) : Built(Weight)
{
    private const int EnoughForAPast = 3;

    public override bool HasPast => BestFirst.Count >= EnoughForAPast;

    public int Firsts => BestFirst.Count(place => place.IsFirst);

    public int InARow => Weeks.Reverse().TakeWhile(week => week.Charts > 0).Count();

    public int SoFar => Weeks.Sum(week => week.Charts);

    public int FirstsSoFar => Weeks.Sum(week => week.Firsts);
}

public sealed record BuiltDaily(double Weight, DailyPlace Entered, IReadOnlyList<DailyPlace> SoFar, int Count) : Built(Weight)
{
    public override Chart Names => Entered.Chart;
}

public sealed record BuiltHardmode(double Weight, Ladder Ladder, Rung? Reached, Move Move, IReadOnlyList<WayStep> Steps) : Built(Weight)
{
    public override bool HasPast => Steps.Count > 1;

    public Rung Next => Ladder.Above(Move.To) ?? Ladder.Rungs[^1];
}

public sealed record BuiltRest(double Weight, IReadOnlyList<Built> Others) : Built(Weight);
