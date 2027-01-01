using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services;

public static class SongFacts
{
    public static string? SpeedOf(Song song, IStringLocalizer<App>? inWords = null)
    {
        if (song.Bpm is not { } bpm) return null;
        var (slowest, fastest) = (Whole(bpm.Min), Whole(bpm.Max));
        return slowest == fastest ? Math.Round(bpm.Min, 2, MidpointRounding.AwayFromZero).ToString("0.##")
            : inWords == null ? $"{slowest}–{fastest}" : inWords["{0} to {1}", slowest, fastest];
    }

    public static string? LengthOf(Song song)
    {
        return song.Duration > TimeSpan.Zero ? $"{(int)song.Duration.TotalMinutes}:{song.Duration.Seconds:00}" : null;
    }

    public static string? CreditOf(Song song)
    {
        return song.Artist != Artists.NoCredit ? song.Artist
            : Artists.WhoMade(song) is { Count: > 0 } known ? string.Join(", ", known) : null;
    }

    private static decimal Whole(decimal speed)
    {
        return Math.Round(speed, MidpointRounding.AwayFromZero);
    }
}
