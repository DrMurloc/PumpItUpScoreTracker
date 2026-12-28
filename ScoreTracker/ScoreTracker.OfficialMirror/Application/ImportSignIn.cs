using System.Security.Authentication;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Application;

internal static class ImportSignIn
{
    public static async Task<string?> SignInForAnImport(this IOfficialSiteClient site, MixEnum mix, string username,
        string password, bool checksLogin, CancellationToken cancellationToken)
    {
        try
        {
            var sid = await site.SignIn(mix, username, password, cancellationToken);
            if (checksLogin) await CheckLogin(site, mix, sid, cancellationToken);
            return sid;
        }
        catch (InvalidCredentialException e) when (!checksLogin || e.InnerException is not HttpRequestException)
        {
            return null;
        }
    }

    private static async Task CheckLogin(IOfficialSiteClient site, MixEnum mix, string sid,
        CancellationToken cancellationToken)
    {
        try
        {
            await site.GetGameCards(mix, sid, cancellationToken);
        }
        catch (NoGameAccountAssociatedException)
        {
        }
        catch (InvalidCredentialException e) when (e.InnerException is NoGameAccountAssociatedException)
        {
        }
    }
}
