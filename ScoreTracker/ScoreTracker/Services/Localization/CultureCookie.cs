using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace ScoreTracker.Web.Services.Localization;

public static class CultureCookie
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(400);

    public static readonly string Name = CookieRequestCultureProvider.DefaultCookieName;

    public static string ValueFor(string culture)
    {
        return Value(new RequestCulture(culture, culture));
    }

    public static string ValueFor(CultureInfo culture, CultureInfo uiCulture)
    {
        return Value(new RequestCulture(culture, uiCulture));
    }

    public static void Write(HttpResponse response, string value)
    {
        response.Cookies.Append(Name, value, new CookieOptions
        {
            MaxAge = Lifetime,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = true,
            HttpOnly = true
        });
    }

    public static void Clear(HttpResponse response)
    {
        response.Cookies.Delete(Name);
    }

    private static string Value(RequestCulture culture)
    {
        return CookieRequestCultureProvider.MakeCookieValue(culture);
    }
}
