using System.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services.Navigation;

public static class MixChoices
{
    public static IReadOnlyList<MixEnum> Primary => Mixes.Primary;

    public static IReadOnlyList<(string Label, MixEnum[] Mixes)> Collections => Mixes.Collections;

    public static string AddressOf(MixEnum mix, string returnUrl)
    {
        return $"/Mix/Set?mix={mix}&redirectUrl={HttpUtility.UrlEncode(returnUrl)}";
    }

    public static string ToStayOnThePage(MixEnum mix, string pageAsItLoaded)
    {
        return $"{AddressOf(mix, pageAsItLoaded)}&stay=true";
    }
}
