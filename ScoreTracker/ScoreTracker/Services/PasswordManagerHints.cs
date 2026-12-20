using System.Collections.Generic;

namespace ScoreTracker.Web.Services;

public static class PasswordManagerHints
{
    public static readonly Dictionary<string, object> PiuGameUsername = new()
    {
        { "name", "username" },
        { "autocomplete", "username" }
    };

    public static readonly Dictionary<string, object> PiuGamePassword = new()
    {
        { "name", "password" },
        { "autocomplete", "current-password" }
    };

    public static readonly Dictionary<string, object> NotALogin = new()
    {
        { "autocomplete", "off" }
    };
}
