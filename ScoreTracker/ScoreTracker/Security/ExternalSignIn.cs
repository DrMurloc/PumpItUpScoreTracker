using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Web.Configuration;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Security;

public static class ExternalSignIn
{
    public const string ResultKey = "signInResult";
    public const string Cancelled = "Cancelled";
    public const string Failed = "Failed";

    public static AuthenticationBuilder AddExternalSignIn(this AuthenticationBuilder authentication,
        DiscordConfiguration discord, GoogleConfiguration google, FacebookConfiguration facebook)
    {
        return authentication
            .AddDiscord("Discord", o => Configure(o, discord.ClientId, discord.ClientSecret))
            .AddGoogle("Google", o => Configure(o, google.ClientId, google.ClientSecret))
            .AddFacebook("Facebook", o => Configure(o, facebook.AppId, facebook.AppSecret));
    }

    private static void Configure(OAuthOptions options, string clientId, string clientSecret)
    {
        options.ClientId = clientId;
        options.ClientSecret = clientSecret;
        options.SignInScheme = "ExternalAuthentication";
        options.Events.OnRemoteFailure = SendBackToLogin;
    }

    private static Task SendBackToLogin(RemoteFailureContext context)
    {
        var query = context.Request.Query;
        var cancelled = query["error"] == "access_denied";
        if (!cancelled)
            context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                .CreateLogger(typeof(ExternalSignIn))
                .LogError(context.Failure, "A {Provider} sign-in failed", context.Scheme.Name);

        var attempt = context.Properties ?? ((OAuthOptions)context.Options).StateDataFormat.Unprotect(query["state"]);
        context.Response.Redirect(SignInReturnUrl.Append(
            $"/Login?{ResultKey}={(cancelled ? Cancelled : Failed)}", StartedFrom(attempt)));
        context.HandleResponse();
        return Task.CompletedTask;
    }

    private static string? StartedFrom(AuthenticationProperties? attempt)
    {
        var connecting = attempt?.RedirectUri?.EndsWith("/Link/Callback", StringComparison.Ordinal) == true;
        return SignInReturnUrl.Of(attempt) ?? (connecting ? "/Account?tab=signin" : null);
    }
}
