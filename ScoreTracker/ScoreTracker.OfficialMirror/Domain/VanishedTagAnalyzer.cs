namespace ScoreTracker.OfficialMirror.Domain;

internal static class VanishedTagAnalyzer
{
    public const int MinimumPlacements = 5;

    public const int ExactMatchesToMerge = 5;

    public const int BoardsPresentToPropose = 3;

    public const int DominanceFactor = 5;

    public const int TailMargin = 20;

    private const decimal PerfectGame = 1_000_000m;

    public static IReadOnlyList<RenameProposal> Analyze(int snapshotId,
        IReadOnlyList<PlayerDimension> players,
        IReadOnlyList<BoardDimension> boards,
        IReadOnlyList<PlacementRow> current,
        IReadOnlyList<PlacementRow> previous)
    {
        var chartBoardIds = boards.Where(b => b.LeaderboardType == LeaderboardTypes.Chart)
            .Select(b => b.Id).ToHashSet();
        var playersById = players.ToDictionary(p => p.Id);

        var currentPlayerIds = current.Select(p => p.PlayerId).ToHashSet();
        var previousPlayerIds = previous.Select(p => p.PlayerId).ToHashSet();

        var currentChart = current.Where(p => chartBoardIds.Contains(p.LeaderboardId)).ToArray();
        var previousChart = previous.Where(p => chartBoardIds.Contains(p.LeaderboardId))
            .GroupBy(p => p.PlayerId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<PlacementRow>)g.ToArray());

        var boardScores = currentChart.GroupBy(p => p.LeaderboardId)
            .ToDictionary(g => g.Key, g => g.Select(p => p.Score).ToArray());

        var appearedByBoard = currentChart
            .Where(p => !previousPlayerIds.Contains(p.PlayerId) && playersById.ContainsKey(p.PlayerId))
            .GroupBy(p => p.LeaderboardId)
            .ToDictionary(g => g.Key, g => g.Select(p => (p.PlayerId, p.Score)).ToArray());
        var appearedBoards = currentChart
            .Where(p => !previousPlayerIds.Contains(p.PlayerId))
            .GroupBy(p => p.PlayerId)
            .ToDictionary(g => g.Key, g => g.Select(p => p.LeaderboardId).ToHashSet());

        var findings = new List<RenameProposal>();
        foreach (var (oldId, oldRows) in previousChart)
        {
            if (currentPlayerIds.Contains(oldId) || oldRows.Count < MinimumPlacements) continue;
            if (!playersById.TryGetValue(oldId, out var oldPlayer)) continue;

            var best = BestCandidate(oldRows, appearedByBoard, playersById, oldPlayer.UserId,
                out var runnerUpExact);
            var suspicious = CountSuspiciousAbsences(oldRows, boardScores,
                best == null ? null : appearedBoards.GetValueOrDefault(best.Value.PlayerId));

            var candidate = best == null ? null : playersById[best.Value.PlayerId];
            var evidence = new RenameEvidence(oldRows.Count, best?.Present ?? 0, best?.ExactNonPg ?? 0,
                best?.ExactPg ?? 0, runnerUpExact, suspicious,
                candidate != null && AvatarsAgree(oldPlayer, candidate));

            findings.Add(new RenameProposal(0, oldId, candidate?.Id, oldPlayer.Username, candidate?.Username,
                Verdict(best, runnerUpExact, suspicious), evidence, ProposalStatuses.Pending, snapshotId));
        }

        return findings;
    }

    private static string Verdict(Candidate? best, int runnerUpExact, int suspiciousAbsences)
    {
        if (suspiciousAbsences > 0) return VanishVerdicts.Suspicious;
        if (best == null) return VanishVerdicts.DroppedOff;

        if (best.Value.ExactNonPg >= ExactMatchesToMerge)
            return best.Value.ExactNonPg >= DominanceFactor * runnerUpExact
                ? VanishVerdicts.Merge
                : VanishVerdicts.Ambiguous;

        return best.Value.Present >= BoardsPresentToPropose && best.Value.ExactNonPg >= 1
            ? VanishVerdicts.Propose
            : VanishVerdicts.DroppedOff;
    }

    private static Candidate? BestCandidate(IReadOnlyList<PlacementRow> oldRows,
        IReadOnlyDictionary<int, (int PlayerId, decimal Score)[]> appearedByBoard,
        IReadOnlyDictionary<int, PlayerDimension> playersById, Guid? oldUserId, out int runnerUpExact)
    {
        var tally = new Dictionary<int, Candidate>();
        foreach (var row in oldRows)
        {
            if (!appearedByBoard.TryGetValue(row.LeaderboardId, out var onBoard)) continue;
            foreach (var (playerId, score) in onBoard)
            {
                if (ClaimedByAnotherAccount(playersById, playerId, oldUserId)) continue;
                tally.TryGetValue(playerId, out var candidate);
                candidate.PlayerId = playerId;
                candidate.Present++;
                if (score < row.Score) candidate.Regressions++;
                else if (score == row.Score && row.Score == PerfectGame) candidate.ExactPg++;
                else if (score == row.Score) candidate.ExactNonPg++;
                tally[playerId] = candidate;
            }
        }

        var ranked = tally.Values.Where(c => c.Regressions == 0)
            .OrderByDescending(c => c.ExactNonPg).ThenByDescending(c => c.Present)
            .ThenBy(c => c.PlayerId)
            .ToArray();
        runnerUpExact = ranked.Length > 1 ? ranked[1].ExactNonPg : 0;
        return ranked.Length == 0 ? null : ranked[0];
    }

    private static int CountSuspiciousAbsences(IReadOnlyList<PlacementRow> oldRows,
        IReadOnlyDictionary<int, decimal[]> boardScores, IReadOnlySet<int>? candidateBoards)
    {
        var suspicious = 0;
        foreach (var row in oldRows)
        {
            if (candidateBoards != null && candidateBoards.Contains(row.LeaderboardId)) continue;
            if (!boardScores.TryGetValue(row.LeaderboardId, out var scores)) continue;

            var wouldRank = scores.Count(s => s > row.Score) + 1;
            if (wouldRank <= scores.Length - TailMargin) suspicious++;
        }

        return suspicious;
    }

    private static bool ClaimedByAnotherAccount(IReadOnlyDictionary<int, PlayerDimension> playersById,
        int candidateId, Guid? oldUserId)
    {
        if (oldUserId == null) return false;
        return playersById.TryGetValue(candidateId, out var candidate) &&
               candidate.UserId != null && candidate.UserId != oldUserId;
    }

    private static bool AvatarsAgree(PlayerDimension old, PlayerDimension candidate) =>
        old.Avatar != null && candidate.Avatar != null &&
        string.Equals(old.Avatar.ToString(), candidate.Avatar.ToString(), StringComparison.OrdinalIgnoreCase);

    private struct Candidate
    {
        public int PlayerId;
        public int Present;
        public int Regressions;
        public int ExactNonPg;
        public int ExactPg;
    }
}
