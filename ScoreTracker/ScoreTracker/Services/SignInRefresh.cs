using Microsoft.JSInterop;

namespace ScoreTracker.Web.Services;

public static class SignInRefresh
{
    public static async Task RefreshSignInAsync(this IJSRuntime browser)
    {
        var login = await browser.InvokeAsync<IJSObjectReference>("import", "./js/helpers.js");
        await login.InvokeVoidAsync("refreshLogin");
    }
}
