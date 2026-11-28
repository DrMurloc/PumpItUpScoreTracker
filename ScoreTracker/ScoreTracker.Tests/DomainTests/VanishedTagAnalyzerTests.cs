using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.OfficialMirror.Domain;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class VanishedTagAnalyzerTests
{
    private const int SnapshotId = 5;
    private const int RatingBoardId = 99;
    private const int OldId = 1;
    private const int NewId = 2;
    private static readonly Uri OneAvatar = new("https://example.invalid/av1.png");
    private static readonly Uri AnotherAvatar = new("https://example.invalid/av2.png");

    private static readonly BoardDimension[] Boards = Enumerable.Range(1, 40)
        .Select(id => new BoardDimension(id, LeaderboardTypes.Chart, $"Board {id}", Guid.NewGuid(), "Single", 24))
        .Append(new BoardDimension(RatingBoardId, LeaderboardTypes.Rating, "PUMBILITY", null, null, null))
        .ToArray();

    private static PlayerDimension Player(int id, string username, Uri? avatar = null) =>
        new(id, username, avatar, null);

    private static PlacementRow[] Rows(int playerId, int fromBoard, int count, decimal baseScore = 950000) =>
        Enumerable.Range(fromBoard, count)
            .Select(boardId => new PlacementRow(boardId, playerId, 3, baseScore + boardId))
            .ToArray();

    private static PlacementRow[] Crowd(int boardId, int count, decimal topScore = 999000) =>
        Enumerable.Range(0, count)
            .Select(i => new PlacementRow(boardId, 1000 + i, i + 1, topScore - i * 100))
            .ToArray();

    private static RenameProposal Single(IReadOnlyList<PlacementRow> current,
        IReadOnlyList<PlacementRow> previous, params PlayerDimension[] players) =>
        Assert.Single(VanishedTagAnalyzer.Analyze(SnapshotId, players, Boards, current, previous));

    [Fact]
    [Trait("Verifies", "RENAME-005")]
    public void ExactScoresUnderANewTagMergeWithoutAnAdmin()
    {
        var finding = Single(Rows(NewId, 1, 8), Rows(OldId, 1, 8),
            Player(OldId, "OLDTAG"), Player(NewId, "NEWTAG"));

        Assert.Equal(VanishVerdicts.Merge, finding.Verdict);
        Assert.Equal(NewId, finding.NewPlayerId);
        Assert.Equal("OLDTAG", finding.OldUsername);
        Assert.Equal("NEWTAG", finding.NewUsername);
        Assert.Equal(8, finding.Evidence.ExactNonPgMatches);
        Assert.Equal(8, finding.Evidence.BoardsPresent);
        Assert.Equal(SnapshotId, finding.CreatedSnapshotId);
    }

    [Fact]
    [Trait("Verifies", "RENAME-004")]
    public void ANewAvatarDoesNotHideARename()
    {
        var finding = Single(Rows(NewId, 1, 8), Rows(OldId, 1, 8),
            Player(OldId, "OLDTAG", OneAvatar), Player(NewId, "NEWTAG", AnotherAvatar));

        Assert.Equal(VanishVerdicts.Merge, finding.Verdict);
        Assert.False(finding.Evidence.AvatarMatched);
    }

    [Fact]
    [Trait("Verifies", "RENAME-004")]
    public void AMatchingAvatarIsRecordedAsEvidence()
    {
        var finding = Single(Rows(NewId, 1, 8), Rows(OldId, 1, 8),
            Player(OldId, "OLDTAG", OneAvatar), Player(NewId, "NEWTAG", OneAvatar));

        Assert.True(finding.Evidence.AvatarMatched);
    }

    [Fact]
    [Trait("Verifies", "RENAME-003")]
    public void ALowerScoreOnAnySingleBoardDisqualifiesTheCandidate()
    {
        var current = Rows(NewId, 1, 7)
            .Append(new PlacementRow(8, NewId, 3, 1))
            .ToArray();

        var finding = Single(current, Rows(OldId, 1, 8), Player(OldId, "OLDTAG"), Player(NewId, "NEWTAG"));

        Assert.Equal(VanishVerdicts.DroppedOff, finding.Verdict);
        Assert.Null(finding.NewPlayerId);
    }

    [Fact]
    [Trait("Verifies", "RENAME-004")]
    [Trait("Verifies", "RENAME-005")]
    public void PerfectGamesAloneIdentifyNobody()
    {
        var previous = Enumerable.Range(1, 6)
            .Select(b => new PlacementRow(b, OldId, 1, 1_000_000m)).ToArray();
        var current = Enumerable.Range(1, 6)
            .Select(b => new PlacementRow(b, NewId, 1, 1_000_000m)).ToArray();

        var finding = Single(current, previous, Player(OldId, "OLDTAG"), Player(NewId, "NEWTAG"));

        Assert.Equal(0, finding.Evidence.ExactNonPgMatches);
        Assert.Equal(6, finding.Evidence.ExactPerfectGames);
        Assert.Equal(VanishVerdicts.DroppedOff, finding.Verdict);
    }

    [Fact]
    [Trait("Verifies", "RENAME-005")]
    public void AScoreThatShouldStillBeRankingGoesToAnAdmin()
    {
        var previous = Rows(OldId, 2, 6).Append(new PlacementRow(1, OldId, 10, 998050)).ToArray();
        var current = Rows(NewId, 2, 6).Concat(Crowd(1, 60)).ToArray();

        var finding = Single(current, previous, Player(OldId, "OLDTAG"), Player(NewId, "NEWTAG"));

        Assert.Equal(VanishVerdicts.Suspicious, finding.Verdict);
        Assert.Equal(1, finding.Evidence.SuspiciousAbsences);
    }

    [Fact]
    [Trait("Verifies", "RENAME-005")]
    public void AnAbsenceAtTheTailOfABoardIsJitterAndIsIgnored()
    {
        var previous = Rows(OldId, 2, 6).Append(new PlacementRow(1, OldId, 50, 994150)).ToArray();
        var current = Rows(NewId, 2, 6).Concat(Crowd(1, 60)).ToArray();

        var finding = Single(current, previous, Player(OldId, "OLDTAG"), Player(NewId, "NEWTAG"));

        Assert.Equal(0, finding.Evidence.SuspiciousAbsences);
        Assert.Equal(VanishVerdicts.Merge, finding.Verdict);
    }

    [Fact]
    [Trait("Verifies", "RENAME-005")]
    public void TwoComparableCandidatesAreNeverGuessedBetween()
    {
        var current = Rows(NewId, 1, 8).Concat(Rows(3, 1, 6)).ToArray();

        var finding = Single(current, Rows(OldId, 1, 8),
            Player(OldId, "OLDTAG"), Player(NewId, "CLOSE_A"), Player(3, "CLOSE_B"));

        Assert.Equal(VanishVerdicts.Ambiguous, finding.Verdict);
        Assert.Equal(8, finding.Evidence.ExactNonPgMatches);
        Assert.Equal(6, finding.Evidence.RunnerUpExactMatches);
    }

    [Fact]
    [Trait("Verifies", "RENAME-005")]
    public void AnOverwhelmingLeaderSettlesItAlone()
    {
        var current = Rows(NewId, 1, 25).Concat(Rows(3, 1, 5)).ToArray();

        var finding = Single(current, Rows(OldId, 1, 25),
            Player(OldId, "OLDTAG"), Player(NewId, "OBVIOUS"), Player(3, "COINCIDENCE"));

        Assert.Equal(VanishVerdicts.Merge, finding.Verdict);
        Assert.Equal(NewId, finding.NewPlayerId);
        Assert.Equal(5, finding.Evidence.RunnerUpExactMatches);
    }

    [Fact]
    [Trait("Verifies", "RENAME-005")]
    public void AFittingButThinCandidateIsProposedRatherThanMerged()
    {
        var current = new[]
        {
            new PlacementRow(1, NewId, 1, 950001),
            new PlacementRow(2, NewId, 1, 999999),
            new PlacementRow(3, NewId, 1, 999999)
        };

        var finding = Single(current, Rows(OldId, 1, 6), Player(OldId, "OLDTAG"), Player(NewId, "MAYBE"));

        Assert.Equal(VanishVerdicts.Propose, finding.Verdict);
        Assert.Equal(1, finding.Evidence.ExactNonPgMatches);
        Assert.Equal(3, finding.Evidence.BoardsPresent);
    }

    [Fact]
    [Trait("Verifies", "RENAME-005")]
    public void ATagThatSimplyGotPassedIsRecordedNotActioned()
    {
        var finding = Single(Array.Empty<PlacementRow>(), Rows(OldId, 1, 6), Player(OldId, "OLDTAG"));

        Assert.Equal(VanishVerdicts.DroppedOff, finding.Verdict);
        Assert.Null(finding.NewPlayerId);
        Assert.Null(finding.NewUsername);
        Assert.Equal(6, finding.Evidence.OldPlacements);
    }

    [Fact]
    [Trait("Verifies", "RENAME-002")]
    public void ATagStillHoldingARatingRowHasNotLeft()
    {
        var current = Rows(NewId, 1, 8).Append(new PlacementRow(RatingBoardId, OldId, 40, 15000)).ToArray();

        Assert.Empty(VanishedTagAnalyzer.Analyze(SnapshotId,
            new[] { Player(OldId, "OLDTAG"), Player(NewId, "NEWTAG") }, Boards, current, Rows(OldId, 1, 8)));
    }

    [Fact]
    [Trait("Verifies", "RENAME-002")]
    public void ATagWithTooLittleHistoryIsNotWorthExplaining()
    {
        Assert.Empty(VanishedTagAnalyzer.Analyze(SnapshotId,
            new[] { Player(OldId, "OLDTAG"), Player(NewId, "NEWTAG") }, Boards,
            Rows(NewId, 1, 4), Rows(OldId, 1, 4)));
    }

    [Fact]
    [Trait("Verifies", "RENAME-003")]
    public void ATagAlreadyOnTheBoardsLastWeekIsNotACandidate()
    {
        var previous = Rows(OldId, 1, 8).Concat(Rows(NewId, 20, 1)).ToArray();

        var finding = Single(Rows(NewId, 1, 8), previous, Player(OldId, "OLDTAG"), Player(NewId, "NEWTAG"));

        Assert.Equal(VanishVerdicts.DroppedOff, finding.Verdict);
        Assert.Null(finding.NewPlayerId);
    }

    [Fact]
    [Trait("Verifies", "RENAME-005")]
    public void ExactlyTheThresholdMerges()
    {
        var finding = Single(Rows(NewId, 1, VanishedTagAnalyzer.ExactMatchesToMerge),
            Rows(OldId, 1, VanishedTagAnalyzer.ExactMatchesToMerge),
            Player(OldId, "OLDTAG"), Player(NewId, "NEWTAG"));

        Assert.Equal(VanishVerdicts.Merge, finding.Verdict);
        Assert.Equal(VanishedTagAnalyzer.ExactMatchesToMerge, finding.Evidence.ExactNonPgMatches);
    }
}
