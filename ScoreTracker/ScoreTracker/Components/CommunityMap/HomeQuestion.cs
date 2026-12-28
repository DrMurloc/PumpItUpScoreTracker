using System.Web;
using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.CommunityMap;

public static class HomeQuestion
{
    public const string NotNowSettingKey = "Communities__HomeNotNow";
    public const string OpensIn = "set";

    public static HomeStep? Of(User? reader)
    {
        return reader switch
        {
            { Country: null } => HomeStep.Country,
            { State: null } when reader.Country?.ToString() == Places.UnitedStates => HomeStep.State,
            _ => null
        };
    }

    public static string NameOf(this IStringLocalizer<App> l, HomeStep step)
    {
        return step == HomeStep.Country ? l["Set your country"] : l["Set your state"];
    }

    public static string AddressOf(HomeStep step)
    {
        var level = step == HomeStep.State ? $"place={HttpUtility.UrlEncode(Places.UnitedStates)}&" : "";
        return $"/Communities?{level}{OpensIn}={step}";
    }
}
