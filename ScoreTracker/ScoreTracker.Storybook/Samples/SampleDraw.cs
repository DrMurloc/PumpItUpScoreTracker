using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Storybook;

public static class SampleDraw
{
    public const string Results = "Gargoyle - FULL SONG - S21\n~~Odin D23~~\nAltale D23\nINFINITY S21\nYOU AND I S21\nThe End of the World ft. Skizzo S20";

    public static readonly Chart IoliteSky = SampleCharts.IoliteSky;
    public static readonly Chart GoodNight = SampleCharts.S("Good Night", 20);
    public static readonly Chart Chimera = SampleCharts.D("Chimera", 22);
    public static readonly Chart Paradoxx = SampleCharts.ParadoxxLower;
    public static readonly Chart SpookyMacaron = SampleCharts.S("Spooky Macaron", 22);
    public static readonly Chart MilK = SampleCharts.D("MilK", 21);

    public static readonly IReadOnlyList<Chart> Twelve =
    [
        MilK, GoodNight, Paradoxx, SpookyMacaron, IoliteSky, Chimera, SampleCharts.S("Curiosity Overdrive", 20), SampleCharts.S("Telling Fortune Flower", 23), SampleCharts.S("Le Grand Bleu", 18), SampleCharts.D("Murdoch vs Otada", 21), SampleCharts.LongestName, SampleCharts.S("Full Moon", 16)
    ];
}
