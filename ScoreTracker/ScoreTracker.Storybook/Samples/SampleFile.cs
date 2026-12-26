namespace ScoreTracker.Storybook;

public sealed record SampleFile(string Name, long Size, int Width = 0, string? Text = null)
{
    public static readonly SampleFile[] ForAPhoto = [new("IMG_2043.jpg", 3_100_000, 2016), new("20261021_221407.jpg", 14_200_000, 4032), new("result.pdf", 84_000)];

    private static readonly string Scores = string.Join('\n', SampleScores.All.Select(score => $"\"{score.Chart.Song.Name}\",{score.Chart.DifficultyString},{score.Number},{score.Plate}").Prepend("Song,Difficulty,Score,Plate"));

    public static readonly SampleFile[] ForScores = [new("my-scores.csv", Scores.Length, Text: Scores), new("all-my-plays.xlsx", 84_000), new("IMG_2043.jpg", 3_100_000, 2016)];

    public string Ending => Name[(Name.LastIndexOf('.') + 1)..];

    public string InWords => Size < 1_000_000 ? $"{Math.Round(Size / 1e3)} KB" : $"{Size / 1e6:N1} MB";
}
