using System.Collections.Concurrent;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Storybook;

public static class SampleCharts
{
    private static readonly ConcurrentDictionary<(string Song, ChartType Type, int Level), Chart> Made = [];

    private static int _made;

    public static readonly Chart Odin = D("Odin", 23);
    public static readonly Chart Cleaner = S("Cleaner - SHORT CUT -", 22);
    public static readonly Chart FourNt = S("4NT", 22);
    public static readonly Chart See = S("See", 22);
    public static readonly Chart Altale = D("Altale", 23);
    public static readonly Chart AltaleSingle = S("Altale", 21);
    public static readonly Chart Paradoxx = S("Paradoxx", 26);
    public static readonly Chart ParadoxxLower = S("Paradoxx", 21);
    public static readonly Chart SolveMyHurt = D("Solve My Hurt", 23);
    public static readonly Chart SolveMyHurtSingle = S("Solve My Hurt", 21);
    public static readonly Chart StarCommand = D("Star Command", 23);
    public static readonly Chart NeoCatharsis = S("Neo Catharsis", 25);
    public static readonly Chart Dancing = S("Dancing", 20);
    public static readonly Chart EightSix = S("8 6", 20);
    public static readonly Chart EightSixFullSong = S("8 6 - FULL SONG -", 21);
    public static readonly Chart EightSixFullSongDouble = D("8 6 - FULL SONG -", 23);
    public static readonly Chart LongestName = S("Pneumonoultramicroscopicsilicovolcanoconiosis ft. Kagamine Len/GUMI", 20);
    public static readonly Chart Digitalis = D("Digitalis", 21);
    public static readonly Chart WithoutAPicture = Digitalis with { Song = Digitalis.Song with { ImagePath = new Uri(Digitalis.Song.ImagePath + SamplePictures.DidNotCome) } };
    public static readonly Chart CapriceOfDjOtada = S("Caprice of DJ Otada", 21);
    public static readonly Chart Infinity = S("INFINITY", 21);
    public static readonly Chart BeethovenInfluenza = S("Beethoven Influenza", 21);
    public static readonly Chart Stager = S("STAGER", 19);
    public static readonly Chart NineteenFifty = S("1950", 25);
    public static readonly Chart NineteenFiftyLower = S("1950", 20);
    public static readonly Chart IoliteSky = D("Iolite Sky", 21);
    public static readonly Chart PrimaMateria = S("PRiMA MATERiA", 21);

    public static Chart In(this Chart chart, MixEnum mix) => chart with { Mix = mix };

    internal static Chart S(string song, int level) => Make(song, ChartType.Single, level);

    internal static Chart D(string song, int level) => Make(song, ChartType.Double, level);

    internal static Chart Of(string song, ChartType type, int level) => SampleSongs.All.Any(known => known.Name == song) ? Make(song, type, level) : Made.GetOrAdd((song, type, level), _ => New(SampleSongs.WithoutAPicture(song), type, level));

    private static Chart Make(string song, ChartType type, int level) => Made.GetOrAdd((song, type, level), _ => New(SampleSongs.Named(song), type, level));

    internal static Chart New(Song song, ChartType type, int level) => new(new Guid(Interlocked.Increment(ref _made), 0, 0, new byte[8]), MixEnum.Phoenix2, song, type, level, MixEnum.Phoenix2, null, null);
}
