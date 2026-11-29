using System;
using System.Linq;
using ScoreTracker.OfficialMirror.Domain;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class FailureTextTests
{
    private static Exception Caught(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            return e;
        }

        throw new InvalidOperationException("nothing was thrown");
    }

    private static void ParseThenWrap()
    {
        try
        {
            int.Parse("not a number");
        }
        catch (FormatException inner)
        {
            throw new InvalidOperationException("the week could not be worked out", inner);
        }
    }

    [Fact]
    [Trait("Verifies", "SWEEP-014")]
    public void EveryExceptionIsNamedBeforeAnyFrame()
    {
        var lines = FailureText.Of(Caught(ParseThenWrap)).Split('\n');

        Assert.Equal("System.InvalidOperationException: the week could not be worked out", lines[0].TrimEnd());
        Assert.StartsWith("System.FormatException: ", lines[1]);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-014")]
    public void OnlyThisCodebasesFramesAreKept()
    {
        var frames = FailureText.Of(Caught(ParseThenWrap)).Split('\n').Skip(2).ToArray();

        Assert.Contains(frames, f => f.Contains("FailureTextTests.ParseThenWrap", StringComparison.Ordinal));
        Assert.DoesNotContain(frames, f => f.TrimStart().StartsWith("at System.", StringComparison.Ordinal));
    }
}
