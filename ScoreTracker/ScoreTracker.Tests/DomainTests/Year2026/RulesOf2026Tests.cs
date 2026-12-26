using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.Tests.ArchitectureTests;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class RulesOf2026Tests
{
    private const string FingerprintOfTheRules = "3:61A67FD50526056A";

    private static readonly string[] WhatDecidesATypeOrAKindOfYear =
    {
        "ArtistsPlayed", "BadgeRanks", "Badges", "Crowd", "FinishedTogether", "HigherLevel", "HowTheyHit", "JudgedRuns",
        "KindsOfYear", "OwnClock", "OwnDays", "PlayersYear", "PumbilityHabit", "PumbilityPool", "SetWeekdays", "TheirYear",
        "Types", "WhatHappenedTo", "WhatTheyPick", "WhatTheyPlayNext", "WhenTheyPlay", "WholeSessions", "WhoTheyPlayWith",
        "YearOnPhoenix"
    };

    [Fact]
    [Trait("Verifies", "DECK-005")]
    public void WhoeverChangesTheRulesSaysWhetherTypesAndYearsAreChosenAnew()
    {
        var rules = string.Concat(WhatDecidesATypeOrAKindOfYear
            .Select(file => SourceTree.ReadAllText($"ScoreTracker/ScoreTracker.Recaps/Domain/Year2026/{file}.cs").ReplaceLineEndings("\n")));
        var fingerprint = $"{RulesOf2026.Version}:{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rules)))[..16]}";

        Assert.True(fingerprint == FingerprintOfTheRules,
            "The code that gives a player their type and their kind of year has changed. If somebody could come out differently, "
            + "raise RulesOf2026.Version: until then everybody keeps what they have while it still holds. "
            + $"Either way, FingerprintOfTheRules here becomes \"{fingerprint}\".");
    }
}
