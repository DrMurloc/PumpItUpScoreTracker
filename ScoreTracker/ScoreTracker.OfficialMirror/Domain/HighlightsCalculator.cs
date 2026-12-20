using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.OfficialMirror.Domain;

internal sealed record HighlightsInput(
    MixEnum Mix,
    int SnapshotId,
    bool IsBaseline,
    IReadOnlyList<BoardDimension> Boards,
    IReadOnlyList<PlacementRow> Current,
    IReadOnlyList<PlacementRow>? Previous,
    IReadOnlyList<BoardRecordRow> BoardRecords,
    IReadOnlyList<FolderRecordRow> FolderRecords,
    CrossMixRecordHighs? CrossMix = null,
    IReadOnlySet<int>? PreviouslySeenPlayerIds = null,
    ScoringConfiguration? Scoring = null,
    bool IncludeRecordKinds = true);

internal sealed record HighlightsResult(
    IReadOnlyList<HighlightRow> Highlights,
    IReadOnlyList<BoardRecordRow> UpdatedBoardRecords,
    IReadOnlyList<FolderRecordRow> UpdatedFolderRecords);

internal static class HighlightsCalculator
{
    public const int MoversTaken = 8;
    public const int BoardsClimbedTaken = 8;
    public const int HighlightMinimumLevel = 24;
    public const int GainersTaken = 3;
    public const string PumbilityBoardName = "PUMBILITY";
    public static readonly int[] FloorRanks = { 100, 1000 };

    public static HighlightsResult Calculate(HighlightsInput input)
    {
        var chartBoards = input.Boards
            .Where(b => b.LeaderboardType == LeaderboardTypes.Chart && b.ChartType != ChartType.CoOp.ToString())
            .ToDictionary(b => b.Id);
        var currentByBoard = input.Current.GroupBy(p => p.LeaderboardId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<PlacementRow>)g.ToArray());
        var previousByBoard = (input.Previous ?? Array.Empty<PlacementRow>()).GroupBy(p => p.LeaderboardId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<PlacementRow>)g.ToArray());

        var (updatedBoardRecords, updatedFolderRecords, beatenBoards) =
            UpdateRecords(input, chartBoards, currentByBoard);

        if (!input.IncludeRecordKinds)
        {
            updatedBoardRecords = Array.Empty<BoardRecordRow>();
            updatedFolderRecords = Array.Empty<FolderRecordRow>();
        }

        if (input.IsBaseline)
            return new HighlightsResult(Array.Empty<HighlightRow>(), updatedBoardRecords, updatedFolderRecords);

        var highlights = new List<HighlightRow>();
        highlights.AddRange(Movers(input.Boards, currentByBoard, previousByBoard));
        highlights.AddRange(BoardsClimbed(chartBoards, currentByBoard, previousByBoard, input.Previous != null));
        if (input.IncludeRecordKinds)
            highlights.AddRange(RecordHighlights(input, chartBoards, previousByBoard, beatenBoards));
        highlights.AddRange(HeroSummary(input, chartBoards, currentByBoard, previousByBoard));

        return new HighlightsResult(highlights, updatedBoardRecords, updatedFolderRecords);
    }

    private static IEnumerable<HighlightRow> HeroSummary(HighlightsInput input,
        IReadOnlyDictionary<int, BoardDimension> chartBoards,
        IReadOnlyDictionary<int, IReadOnlyList<PlacementRow>> currentByBoard,
        IReadOnlyDictionary<int, IReadOnlyList<PlacementRow>> previousByBoard)
    {
        var debuts = Array.Empty<(int PlayerId, int BestPlace)>();
        var debutTotal = 0;
        if (input.PreviouslySeenPlayerIds is { } seen)
        {
            var byPlayer = currentByBoard
                .Where(kv => chartBoards.ContainsKey(kv.Key))
                .SelectMany(kv => kv.Value)
                .Where(p => !seen.Contains(p.PlayerId))
                .GroupBy(p => p.PlayerId)
                .Select(g => (PlayerId: g.Key, BestPlace: g.Min(p => p.Place)))
                .OrderBy(d => d.BestPlace).ThenBy(d => d.PlayerId)
                .ToArray();
            debutTotal = byPlayer.Length;
            debuts = byPlayer;
        }

        for (var i = 0; i < debuts.Length; i++)
            yield return new HighlightRow(HighlightKinds.Debut, i + 1, debuts[i].PlayerId, null, null, null,
                null, null, null, debuts[i].BestPlace, null, null);

        if (input.Previous != null)
        {
            var newEntries = 0;
            var upscored = 0;
            var active = new HashSet<int>();
            foreach (var (boardId, placements) in currentByBoard)
            {
                if (!chartBoards.ContainsKey(boardId)) continue;
                var previousScores = previousByBoard.TryGetValue(boardId, out var prev)
                    ? prev.ToDictionary(p => p.PlayerId, p => p.Score)
                    : new Dictionary<int, decimal>();
                foreach (var placement in placements)
                    if (!previousScores.TryGetValue(placement.PlayerId, out var was))
                    {
                        newEntries++;
                        active.Add(placement.PlayerId);
                    }
                    else if (placement.Score > was)
                    {
                        upscored++;
                        active.Add(placement.PlayerId);
                    }
            }

            yield return new HighlightRow(HighlightKinds.WeeklyPulse, 1, null, null, null, null, null,
                debutTotal, null, active.Count, newEntries, upscored);
        }

        var pumbility = input.Boards.FirstOrDefault(b =>
            b.LeaderboardType == LeaderboardTypes.Rating && b.Name == PumbilityBoardName);
        if (pumbility == null || !currentByBoard.TryGetValue(pumbility.Id, out var currentBoard)) yield break;

        if (input.Previous != null && previousByBoard.TryGetValue(pumbility.Id, out var previousBoard))
        {
            var previousByPlayer = previousBoard
                .GroupBy(p => p.PlayerId)
                .ToDictionary(g => g.Key, g => g.First());
            var floorValue = previousBoard.Min(p => p.Score);
            var floorPlace = previousBoard.Count + 1;
            var gainers = currentBoard
                .Select(p => previousByPlayer.TryGetValue(p.PlayerId, out var was)
                    ? (Placement: p, WasScore: was.Score, WasPlace: was.Place)
                    : (Placement: p, WasScore: floorValue, WasPlace: floorPlace))
                .Where(g => g.Placement.Score > g.WasScore)
                .OrderByDescending(g => g.Placement.Score - g.WasScore)
                .ThenBy(g => g.Placement.Place)
                .Take(GainersTaken)
                .ToArray();
            for (var i = 0; i < gainers.Length; i++)
            {
                var (placement, wasScore, wasPlace) = gainers[i];
                yield return new HighlightRow(HighlightKinds.PumbilityGainer, i + 1, placement.PlayerId,
                    null, pumbility.Id, null, null, wasPlace, null, placement.Score, wasScore,
                    placement.Place);
            }
        }

        if (input.Scoring == null) yield break;
        var ordered = currentBoard.OrderBy(p => p.Place).ToArray();
        var orderedPrevious = (previousByBoard.TryGetValue(pumbility.Id, out var prevBoard)
                ? prevBoard
                : Array.Empty<PlacementRow>())
            .OrderBy(p => p.Place).ToArray();
        foreach (var rank in FloorRanks)
        {
            var value = CutlineCalculator.ValueAtRank(ordered, rank);
            if (value == null) continue;
            var prevValue = CutlineCalculator.ValueAtRank(orderedPrevious, rank);
            var level = CutlineCalculator.LevelFor(input.Scoring, ChartType.Single,
                PhoenixLetterGrade.SS, value.Value);
            var prevLevel = prevValue == null
                ? null
                : CutlineCalculator.LevelFor(input.Scoring, ChartType.Single,
                    PhoenixLetterGrade.SS, prevValue.Value);
            yield return new HighlightRow(HighlightKinds.FloorMark, rank, null, null,
                pumbility.Id, null, null, level, null, value, prevValue, prevLevel);
        }
    }

    private static (IReadOnlyList<BoardRecordRow> Boards, IReadOnlyList<FolderRecordRow> Folders,
        List<BeatenBoard> Beaten) UpdateRecords(HighlightsInput input,
            IReadOnlyDictionary<int, BoardDimension> chartBoards,
            IReadOnlyDictionary<int, IReadOnlyList<PlacementRow>> currentByBoard)
    {
        var boardRecords = input.BoardRecords.ToDictionary(r => r.LeaderboardId);
        var folderRecords = input.FolderRecords.ToDictionary(r => (r.ChartType, r.Level));
        var updatedBoards = new List<BoardRecordRow>();
        var beaten = new List<BeatenBoard>();
        var folderTouched = new HashSet<(string, int)>();

        foreach (var (boardId, placements) in currentByBoard)
        {
            if (!chartBoards.TryGetValue(boardId, out var board) || board.Level == null) continue;

            var top = (int)placements.Max(p => p.Score);
            var hadRecord = boardRecords.TryGetValue(boardId, out var record);
            var previousHigh = hadRecord ? record!.HighScore : (int?)null;
            if (previousHigh == null || top > previousHigh)
            {
                var updated = new BoardRecordRow(boardId, top, input.SnapshotId);
                boardRecords[boardId] = updated;
                updatedBoards.Add(updated);
                if (previousHigh != null)
                    beaten.Add(new BeatenBoard(board, previousHigh.Value, top));
            }

            var folderKey = (board.ChartType!, board.Level.Value);
            var folderHigh = folderRecords.TryGetValue(folderKey, out var folder) ? folder.HighScore : (int?)null;
            if (folderHigh == null || top > folderHigh)
            {
                folderRecords[folderKey] = new FolderRecordRow(folderKey.Item1, folderKey.Item2, top,
                    input.SnapshotId);
                folderTouched.Add(folderKey);
            }
        }

        var updatedFolders = folderTouched.Select(key => folderRecords[key]).ToArray();
        return (updatedBoards, updatedFolders, beaten);
    }

    private static IEnumerable<HighlightRow> Movers(IReadOnlyList<BoardDimension> boards,
        IReadOnlyDictionary<int, IReadOnlyList<PlacementRow>> currentByBoard,
        IReadOnlyDictionary<int, IReadOnlyList<PlacementRow>> previousByBoard)
    {
        var pumbility = boards.FirstOrDefault(b =>
            b.LeaderboardType == LeaderboardTypes.Rating && b.Name == PumbilityBoardName);
        if (pumbility == null) yield break;
        if (!currentByBoard.TryGetValue(pumbility.Id, out var current) ||
            !previousByBoard.TryGetValue(pumbility.Id, out var previous)) yield break;

        var previousPlaces = previous.ToDictionary(p => p.PlayerId, p => p.Place);
        var enteredFrom = previous.Count + 1;
        var movers = current
            .Select(p => (Placement: p,
                PreviousPlace: previousPlaces.TryGetValue(p.PlayerId, out var was) ? was : enteredFrom))
            .Where(m => m.PreviousPlace > m.Placement.Place)
            .OrderByDescending(m => m.PreviousPlace - m.Placement.Place).ThenBy(m => m.Placement.Place)
            .Take(MoversTaken)
            .ToArray();
        for (var i = 0; i < movers.Length; i++)
        {
            var (placement, previousPlace) = movers[i];
            yield return new HighlightRow(HighlightKinds.PumbilityMover, i + 1, placement.PlayerId, null,
                pumbility.Id, null, null, null, null, placement.Score,
                previousPlace, placement.Place);
        }
    }

    private static IEnumerable<HighlightRow> BoardsClimbed(
        IReadOnlyDictionary<int, BoardDimension> chartBoards,
        IReadOnlyDictionary<int, IReadOnlyList<PlacementRow>> currentByBoard,
        IReadOnlyDictionary<int, IReadOnlyList<PlacementRow>> previousByBoard,
        bool hasPrevious)
    {
        if (!hasPrevious) yield break;

        var climbs = new Dictionary<int, (int Boards, int NetPlaces, int Entered)>();
        foreach (var (boardId, placements) in currentByBoard)
        {
            if (!chartBoards.ContainsKey(boardId)) continue;

            var previousPlaces = previousByBoard.TryGetValue(boardId, out var previous)
                ? previous.ToDictionary(p => p.PlayerId, p => p.Place)
                : new Dictionary<int, int>();
            foreach (var placement in placements)
            {
                var hadPlace = previousPlaces.TryGetValue(placement.PlayerId, out var previousPlace);
                if (hadPlace && previousPlace <= placement.Place) continue;

                var gained = hadPlace
                    ? previousPlace - placement.Place
                    : Math.Max(1, placements.Count - placement.Place + 1);
                var (boardCount, netPlaces, entered) = climbs.TryGetValue(placement.PlayerId, out var tally)
                    ? tally
                    : (0, 0, 0);
                climbs[placement.PlayerId] =
                    (boardCount + 1, netPlaces + gained, entered + (hadPlace ? 0 : 1));
            }
        }

        var ranked = climbs
            .OrderByDescending(kv => kv.Value.NetPlaces).ThenByDescending(kv => kv.Value.Boards)
            .Take(BoardsClimbedTaken)
            .ToArray();
        for (var i = 0; i < ranked.Length; i++)
            yield return new HighlightRow(HighlightKinds.BoardsClimbed, i + 1, ranked[i].Key, null, null, null,
                null, ranked[i].Value.Entered, null, null, ranked[i].Value.NetPlaces, ranked[i].Value.Boards);
    }

    private static IEnumerable<HighlightRow> RecordHighlights(HighlightsInput input,
        IReadOnlyDictionary<int, BoardDimension> chartBoards,
        IReadOnlyDictionary<int, IReadOnlyList<PlacementRow>> previousByBoard,
        List<BeatenBoard> beatenBoards)
    {
        var eligible = beatenBoards
            .Where(b => b.Board.Level >= HighlightMinimumLevel)
            .ToArray();
        var priorFolderHighs = input.FolderRecords.ToDictionary(r => (r.ChartType, r.Level), r => r.HighScore);
        var crossMix = input.CrossMix ?? CrossMixRecordHighs.Empty;

        var folderFirstBoards = new HashSet<int>();
        var folderRows = new List<HighlightRow>();
        foreach (var folderGroup in eligible.GroupBy(b => (b.Board.ChartType!, b.Board.Level!.Value)))
        {
            var priorRank = priorFolderHighs.TryGetValue(folderGroup.Key, out var high)
                ? GradeBandLadder.Of(high, input.Mix).Rank
                : (int?)null;
            if (crossMix.FolderBandRanks.TryGetValue(folderGroup.Key, out var crossFolderRank))
                priorRank = Math.Max(priorRank ?? 0, crossFolderRank);
            if (priorRank == null) continue;

            var folderTop = folderGroup.Max(b => b.NewHigh);
            var (newRank, newBand) = GradeBandLadder.Of(folderTop, input.Mix);
            if (newRank <= priorRank) continue;

            foreach (var beaten in folderGroup.Where(b => b.NewHigh == folderTop))
            {
                folderFirstBoards.Add(beaten.Board.Id);
                folderRows.AddRange(ClaimantRows(input, beaten, HighlightKinds.FolderGradeFirst, newBand,
                    previousByBoard));
            }
        }

        var chartRows = new List<HighlightRow>();
        var numberOneRows = new List<HighlightRow>();
        foreach (var beaten in eligible.Where(b => !folderFirstBoards.Contains(b.Board.Id)))
        {
            var priorRank = GradeBandLadder.Of(beaten.PreviousHigh, input.Mix).Rank;
            if (beaten.Board.ChartId is { } chartId &&
                crossMix.ChartBandRanks.TryGetValue(chartId, out var crossChartRank))
                priorRank = Math.Max(priorRank, crossChartRank);
            var (newRank, newBand) = GradeBandLadder.Of(beaten.NewHigh, input.Mix);
            if (newRank > priorRank)
                chartRows.AddRange(ClaimantRows(input, beaten, HighlightKinds.ChartGradeFirst, newBand,
                    previousByBoard));
            else if (beaten.NewHigh < 1_000_000)
                numberOneRows.AddRange(ClaimantRows(input, beaten, HighlightKinds.NewNumberOne, null,
                    previousByBoard));
        }

        return Order(folderRows).Concat(Order(chartRows)).Concat(Order(numberOneRows));

        static IEnumerable<HighlightRow> Order(List<HighlightRow> rows)
        {
            return rows.OrderByDescending(r => GradeBandLadder.RankOf(r.GradeBand))
                .ThenByDescending(r => r.Score)
                .Select((r, i) => r with { SortOrder = i + 1 });
        }
    }

    private static IEnumerable<HighlightRow> ClaimantRows(HighlightsInput input, BeatenBoard beaten, string kind,
        string? band, IReadOnlyDictionary<int, IReadOnlyList<PlacementRow>> previousByBoard)
    {
        var current = input.Current.Where(p => p.LeaderboardId == beaten.Board.Id).ToArray();
        var dethroned = previousByBoard.TryGetValue(beaten.Board.Id, out var previous)
            ? previous.Where(p => p.Place == 1).OrderBy(p => p.PlayerId).Select(p => (int?)p.PlayerId)
                .FirstOrDefault()
            : null;
        return current.Where(p => (int)p.Score == beaten.NewHigh)
            .Select(p => new HighlightRow(kind, 0, p.PlayerId,
                dethroned == p.PlayerId ? null : dethroned, beaten.Board.Id, beaten.Board.ChartId,
                beaten.Board.ChartType, beaten.Board.Level, band, beaten.NewHigh, beaten.PreviousHigh, null));
    }

    private sealed record BeatenBoard(BoardDimension Board, int PreviousHigh, int NewHigh);
}
