using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Storybook;

public static class SampleSongs
{
    private const string Pictures = "https://piuimages.arroweclip.se/songs/";
    private const int MadeUp = 120;

    public static readonly IReadOnlyList<Song> All =
    [
        Song("Cleaner - SHORT CUT -", "Doin", 120, "CleanerSHORTCUT", SongType.ShortCut),
        Song("Odin", "Gram", 127, "Odin"),
        Song("4NT", "PODA", 105, "4NT"),
        Song("Altale", "sakuzyo", 153, "Altale"),
        Song("8 6 - FULL SONG -", "Dasu", 266, "86FULLSONG", SongType.FullSong),
        Song("PRiMA MATERiA", "Unknown", 127, "PRiMAMATERiA"),
        Song("Paradoxx", "SLAM & Nato", 157, "Paradoxx"),
        Song("The End of the World ft. Skizzo", "MonstDeath feat. Skizzo", 121, "TheEndoftheWorldftSkizzo"),
        Song("Point Break", "BanYa", 101, "PointBreak"),
        Song("See", "Doin", 119, "See"),
        Song("Caprice of DJ Otada", "BanYa Production", 146, "CapriceofDJOtada"),
        Song("Good Night - FULL SONG -", "Dreamcatcher", 120, "GoodNightFULLSONG", SongType.FullSong),
        Song("The Reverie", "uma", 120, "TheReverie"),
        Song("YOU AND I", "Dreamcatcher", 120, "YOUANDI"),
        Song("Gargoyle - FULL SONG -", "Sanxion7", 378, "GargoyleFULLSONG", SongType.FullSong),
        Song("Curiosity Overdrive", "t+pazolite", 122, "CuriosityOverdrive"),
        Song("Spooky Macaron", "Sobrem", 120, "SpookyMacaron"),
        Song("Star Command", "Zircon", 120, "StarCommand"),
        Song("Demon of Laplace", "Quree", 120, "DemonOfLaplace"),
        Song("Hi Bi", "BanYa", 120, "HiBi"),
        Song("That Kitty (PIU Edit.)", "MonstDeath", 120, "ThatKitty"),
        Song("INFINITY", "Lunatic Sounds", 119, "INFINITY"),
        Song("Telling Fortune Flower", "Koharu feat. Renyata", 113, "TellingFortuneFlower"),
        Song("Glimmer Gleam", "Doin", 120, "GlimmerGleam"),
        Song("Achluoias", "D_AAN", 122, "Achluoias"),
        Song("Iolite Sky", "Doin", 120, "IoliteSky"),
        Song("Dancing", "Said", 118, "Dancing"),
        Song("Underworld ft. Skizzo (PIU Edit.)", "MonstDeath vs Neutral Moon", 111, "UnderworldftSkizzoPIUEdit"),
        Song("PARADOXX - SHORT CUT -", "SLAM & Nato", 64, "ParadoxxSHORTCUT", SongType.ShortCut),
        Song("Giselle", "Sobrem a.k.a. Widowmaker", 120, "Giselle"),
        Song("Acquire", "ryhki", 120, "Acquire"),
        Song("Little Munchkin", "Castellia", 120, "LittleMunchkin"),
        Song("Dream To Nightmare", "Nightmare", 110, "DreamToNightmare"),
        Song("F(R)IEND", "D_AAN", 120, "FRIEND"),
        Song("Pneumonoultramicroscopicsilicovolcanoconiosis ft. Kagamine Len/GUMI", "DASU", 121, "PneumonoultramicroscopicsilicovolcanoconiosisftKagamineLenGUMI"),
        Song("ALiVE", "REDALiCE", 128, "Alive"),
        Song("Good Night", "Dreamcatcher", 120, "GoodNight"),
        Song("Kokugen Kairou Labyrinth", "A:llhα & ANE & 2riA", 112, "KokugenKairouLabyrinth"),
        Song("Chase Me", "Dreamcatcher", 120, "ChaseMe"),
        Song("8 6", "Dasu", 125, "86"),
        Song("Rush-More", "litmus*", 116, "RushMore"),
        Song("Paved Garden", "Ginkiha", 107, "PavedGarden"),
        Song("Destr0yer", "Unknown", 161, "Destr0yer"),
        Song("Beethoven Influenza", "BanYa & Warak", 120, "BeethovenInfluenza"),
        Song("Ultimatum", "Cosmograph", 120, "Ultimatum"),
        Song("GLORIA", "Croire", 116, "GLORIA"),
        Song("Darkside of The Mind", "DJ Myosuke & Laur", 120, "DarksideOfTheMind"),
        Song("Nostalgia", "Woody", 120, "Nostalgia"),
        Song("Another Truth", "Novasonic", 120, "AnotherTruth"),
        Song("Feel My Happiness", "3R2", 120, "FeelMyHappiness"),
        Song("Murdoch vs Otada", "ESPITZ vs WONDERTRAVELER Project", 120, "MurdochvsOtada"),
        Song("Appassionata", "Cashew x D_AAN x Jehezukiel", 121, "Appassionata"),
        Song("Showdown", "litmus*", 117, "Showdown"),
        Song("The Last Rebellion", "MonstDeath", 120, "TheLastRebellion"),
        Song("TRICKL4SH 220", "Lite Show Magic", 120, "TRICKL4SH220"),
        Song("What Happened", "Throwdown", 120, "WhatHappened"),
        Song("Solve My Hurt", "Doin", 120, "SolveMyHurt"),
        Song("Solve My Hurt - SHORT CUT -", "Doin", 60, "SolveMyHurtShortcut", SongType.ShortCut),
        Song("Dement ~After Legend~", "Lunatic Sounds", 120, "DementAfterLegend"),
        Song("Cycling!", "Yamajet feat. あまね (COOL&CREATE)", 120, "Cycling"),
        Song("Gargoyle", "Sanxion7", 115, "Gargoyle"),
        Song("Nakakapagpabagabag", "Dasu feat. Kagamine Len", 100, "Nakakapagpabagabag"),
        Song("Scorpion King", "r300k", 119, "ScorpionKing"),
        Song("Le Grand Bleu", "KIEN", 120, "LeGrandBleu"),
        Song("Meteo5cience (GADGET mix)", "Paul Bazooka", 158, "Meteo5cienceGADGETmix"),
        Song("Indestructible", "Matduke", 120, "Indestructible"),
        Song("Necromancy", "Zircon", 120, "Necromancy"),
        Song("Viyella's Nightmare", "Laur", 128, "ViyellasNightmare"),
        Song("MilK", "Morimori Atsushi", 120, "MilK"),
        Song("Neo Catharsis", "TAG underground overlay", 125, "NeoCatharsis"),
        Song("1950", "SLAM", 120, "1950"),
        Song("Escape", "D_AAN", 119, "Escape"),
        Song("Vacuum", "Doin", 115, "Vacuum"),
        Song("HTTP", "Quree", 118, "HTTP"),
        Song("Full Moon", "Dreamcatcher", 120, "FullMoon"),
        Song("Chimera", "Yahpp", 112, "Chimera"),
        Song("Clematis Rapsodia", "Jehezukiel", 105, "ClematisRapsodia"),
        Song("Further", "Doin", 118, "Further"),
        Song("BSPower Explosion", "Memme", 116, "BSPowerExplosion"),
        Song("Cross Over feat. LyuU", "HyuN feat. LyuU", 123, "CrossOverfeatLyuU"),
        Song("ERRORCODE: 0", "Doin remixed by SUNNY", 182, "ERRORCODE0"),
        Song("SONIC BOOM", "USAO", 125, "SonicBoom"),
        Song("STAGER", "Ras", 123, "STAGER"),
        Song("Big Daddy", "USAO", 122, "BigDaddy"),
        Song("Doppelganger", "MonstDeath", 120, "Doppelgangerc"),
        Song("Digitalis", "NeLiME", 120, "Digitalis")
    ];

    public static readonly IReadOnlyList<Song> FromOlderMixes =
    [
        Song("Slam", "Novasonic", 99, "Slam") with { Bpm = 131.99m },
        Song("Passacaglia", "SynthWulf", 113, "Passacaglia") with { Bpm = 175m },
        Song("Extravaganza", "BanYa", 98, "Extravaganza") with { Bpm = 195m },
        Song("Bee", "BanYa", 88, "Bee") with { Bpm = 160m },
        Song("Storm", "KOYOTE", 118, "Storm") with { Bpm = 139m },
        Song("1948", "SLAM", 125, "1948") with { Bpm = 240m },
        Song("1950", "SLAM", 120, "1950") with { Bpm = 200m },
        Song("Beat of The War", "BanYa", 93, "BeatofTheWar") with { Bpm = Bpm.From(140, 202) },
        Song("Neo Catharsis", "TAG underground overlay", 125, "NeoCatharsis") with { Bpm = Bpm.From(120, 300) },
        Song("Adios", "Eun Ji Won", 0, "Adios") with { Bpm = 123m },
        Song("45RPM & Eun Ji Won Mix", "45RPM & Eun Ji Won", 0, "45RPMEunJiWonMix", SongType.Remix) with { Bpm = 123m }
    ];

    public static TimeSpan? KnownLength(this Song song) => song.Duration == TimeSpan.FromSeconds(MadeUp) ? null : song.Duration;

    public static Song Named(string name) => All.First(song => song.Name == name);

    public static Song WithoutAPicture(string name) => new(name, SongType.Arcade, new Uri(Pictures + SamplePictures.DidNotCome), TimeSpan.FromMinutes(2), "Unknown", null);

    private static Song Song(string name, string artist, int seconds, string picture, SongType type = SongType.Arcade) =>
        new(name, type, new Uri($"{Pictures}{picture}.png"), TimeSpan.FromSeconds(seconds), artist, null);
}
