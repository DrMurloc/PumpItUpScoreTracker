using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed class FolderStory
{
    private readonly bool _hasTiers;
    private readonly int _tierOfItsCard;

    public FolderStory(SessionsAnswers answers, Tower tower)
    {
        var (skyline, shown, folders) = (answers.Skyline, answers.Shown!, tower.Folders);
        _hasTiers = skyline.Mix.HasPumbility();
        _tierOfItsCard = answers.BuiltOn.TiersReached.Where(card => card.Folder == tower.Alone).Select(card => card.Tier).FirstOrDefault();
        Tower = tower;
        Size = folders.Sum(skyline.SizeOf);
        var inTheirOrder = tower.Alone is { } alone ? alone.Passes : tower.Passes.OrderBy(pass => pass.Session).ThenBy(pass => pass.Play.OccurredAt).AsEnumerable();
        Passes = inTheirOrder.Where(pass => pass.Session <= shown.At).ToArray();
        Steps = WayUp.Of(Passes, skyline.Sessions, shown);

        var (passed, isNew) = (Passes.Select(pass => pass.Chart.Id).ToHashSet(), Passes.Where(pass => pass.Session == shown.At).Select(pass => pass.Chart.Id).ToHashSet());
        New = answers.Plays.Of(PlayKind.NewPasses).Where(play => isNew.Contains(play.Chart.Id)).DistinctBy(play => play.Chart.Id).ToArray();
        StillOpen = answers.Plays.Of(PlayKind.Breaks).Where(play => IsHere(play.Chart) && !passed.Contains(play.Chart.Id)).DistinctBy(play => play.Chart.Id).ToArray();
        if (_hasTiers && tower.Alone != null) Grades = Passes.Select(BestOn).OfType<int>().Select(score => PhoenixScore.From(score).LetterGradeFor(skyline.Mix)).CountBy(grade => grade).ToDictionary();

        bool IsHere(Chart chart) => folders.Any(folder => folder.Category == chart.Type.Category() && folder.Level == (int)chart.Level);

        int? BestOn(Pass pass) => skyline.PlaysOn(pass.Chart).Where(kept => kept.At <= shown.At && kept.Play is { IsBroken: false, IsStageBroken: false }).Max(kept => kept.Play.Score);
    }

    public Tower Tower { get; }

    public int Size { get; }

    public IReadOnlyList<Pass> Passes { get; }

    public IReadOnlyList<WayStep> Steps { get; }

    public IReadOnlyList<SessionPlay> New { get; }

    public IReadOnlyList<SessionPlay> StillOpen { get; }

    public IReadOnlyDictionary<PhoenixLetterGrade, int>? Grades { get; }

    public int? TierHeld => _hasTiers && FolderCompletionTier.All.LastOrDefault(tier => ChartsFor(tier) <= Passes.Count) is > 0 and var held ? held : null;

    public int? TierAhead => _hasTiers && FolderCompletionTier.All.FirstOrDefault(tier => ChartsFor(tier) > Passes.Count) is > 0 and var ahead ? ahead : null;

    public int ChartsFor(int tier) => tier <= _tierOfItsCard ? Math.Min(BuiltPictures.ChartsFor(tier, Size), Passes.Count) : BuiltPictures.ChartsFor(tier, Size);
}
