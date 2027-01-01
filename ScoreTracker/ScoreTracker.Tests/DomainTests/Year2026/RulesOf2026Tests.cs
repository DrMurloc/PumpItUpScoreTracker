using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.Tests.ArchitectureTests;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class RulesOf2026Tests
{
    private const string FingerprintOfTheRules = "4:3BB2958775DA8A3F";
    private const string FingerprintOfTheRest = "4:2A0741FC4F0EFB5A";

    private const string Recaps = "ScoreTracker/ScoreTracker.Recaps/";

    private static readonly string[] WhoMadeIt = new[] { "Artists.cs", "song-artist-aliases.csv", "step-artist-aliases.csv" }
        .Select(file => $"ScoreTracker/ScoreTracker.Domain/Services/{file}").ToArray();

    private static readonly string[] WhatDecidesATypeOrAKindOfYear = new[]
    {
        "ArtistsPlayed", "Badge", "BadgeRanks", "Badges", "Crowd", "FinishedTogether", "HigherLevel", "HowTheyHit", "JudgedRuns",
        "KindsOfYear", "OtherPeoplesRuns", "OwnClock", "OwnDays", "PlayersYear", "PumbilityHabit", "PumbilityPool", "SetWeekdays",
        "TheirYear", "Types", "WhatHappenedTo", "WhatTheyPick", "WhatTheyPlayNext", "WhenTheyPlay", "WholeSessions", "WhoTheyAre",
        "WhoTheyPlayWith", "YearForOthers", "YearOnPhoenix"
    }.Select(file => $"{Recaps}Domain/Year2026/{file}.cs").ToArray();

    private static string FingerprintOf(int number, IEnumerable<string> files)
    {
        var code = string.Concat(files.Order(StringComparer.Ordinal).Select(file => SourceTree.ReadAllText(file).ReplaceLineEndings("\n")));
        return $"{number}:{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)))[..16]}";
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public void WhoeverChangesTheRulesSaysWhetherTypesAndYearsAreChosenAnew()
    {
        var fingerprint = FingerprintOf(RulesOf2026.Version, WhatDecidesATypeOrAKindOfYear);

        Assert.True(fingerprint == FingerprintOfTheRules,
            "The code that gives a player their type and their kind of year has changed. If somebody could come out differently, "
            + "raise RulesOf2026.Version: until then everybody keeps what they have while it still holds. "
            + $"Either way, FingerprintOfTheRules here becomes \"{fingerprint}\".");
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public void WhoeverChangesARecapSaysWhetherEverybodyIsWorkedOutAgain()
    {
        var rest = SourceTree.Files().Where(file => file.StartsWith($"{Recaps}Domain/", StringComparison.Ordinal))
            .Except(WhatDecidesATypeOrAKindOfYear).Except([$"{Recaps}Domain/Year2026/RulesOf2026.cs"])
            .Append($"{Recaps}Application/RecapReader.cs").Append($"{Recaps}Application/RecapMaker.cs").Concat(WhoMadeIt);
        var fingerprint = FingerprintOf(RulesOf2026.Making, rest);

        Assert.True(fingerprint == FingerprintOfTheRest,
            "The code that works out a recap, or what's kept of a player for the others, has changed. If a recap could say something else, "
            + "or a part holds something else, raise RulesOf2026.Making: after the deploy everybody is worked out again, a few at a time. "
            + "Until then a recap follows with its player's next import, or when somebody opens it. "
            + $"Either way, FingerprintOfTheRest here becomes \"{fingerprint}\".");
    }
}
