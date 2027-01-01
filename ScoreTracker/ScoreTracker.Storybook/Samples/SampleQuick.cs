using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Storybook;

public sealed record SampleQuick(string Words, int Charts, int FirstSong)
{
    private const int Pictures = 3;

    public static readonly IReadOnlyList<SampleQuick> Five = [new("New in v1.03.0", 90, 0), new("Uprated from Phoenix", 300, 3), new("Downrated from Phoenix", 40, 6), new("Not passed", 3300, 9), new("Passed", 1700, 12)];

    public IReadOnlyList<Song> Songs => SampleSongs.All.Skip(FirstSong).Take(Pictures).ToArray();
}
