using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services;

public static class BpmText
{
    public static string Of(Bpm bpm)
    {
        return bpm.Min == bpm.Max ? bpm.Min.ToString("0.##") : $"{bpm.Min:0.##}–{bpm.Max:0.##}";
    }
}
