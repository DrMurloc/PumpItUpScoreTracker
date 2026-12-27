using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Support;

internal static class PiuGameLoginFlow
{
    public const string Username = "e2euser";
    public const string Password = "correct-horse-battery";

    public static async Task SignUpAsync(IPage page)
    {
        await OpenFormAsync(page);
        await page.Locator("input[name='username']").FillAsync(Username);
        await page.Locator("input[name='password']").FillAsync(Password);
        await PressLogInAsync(page);
        await page.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/Setup",
            new PageWaitForURLOptions { Timeout = 60_000 });
    }

    public static Task PressLogInAsync(IPage page)
    {
        return page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Log In" })
            .ClickAsync(new LocatorClickOptions { Timeout = 60_000 });
    }

    public static async Task LogInAsNewUserAsync(IPage page, string mix = "Phoenix 2")
    {
        await SignUpAsync(page);

        await page.Locator("button.setup-gbtn")
            .Filter(new LocatorFilterOptions { HasTextString = mix })
            .First
            .ClickAsync(new LocatorClickOptions { Timeout = 60_000 });

        await page.Locator("button.setup-continue")
            .ClickAsync(new LocatorClickOptions { Timeout = 60_000 });
        await page.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/",
            new PageWaitForURLOptions { Timeout = 60_000 });

        await DismissAnnouncementsAsync(page);
    }

    public static async Task DismissAnnouncementsAsync(IPage page)
    {
        var acknowledge = page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Got it" });
        try
        {
            await acknowledge.WaitForAsync(new LocatorWaitForOptions { Timeout = 5_000 });
        }
        catch (TimeoutException)
        {
            return;
        }

        await acknowledge.ClickAsync();
        await page.Locator("div.mud-overlay-scrim")
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 10_000 });
    }

    public static async Task OpenFormAsync(IPage page)
    {
        var response = await page.GotoAsync("/PiuGameLogin");
        try
        {
            await page.Locator("input[name='username']")
                .WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        }
        catch (TimeoutException)
        {
            var summary = await page.EvaluateAsync<string>(
                "() => [document.querySelector('.titleerror')?.textContent, document.querySelector('.location')?.textContent, document.title].filter(Boolean).join(' | ')");
            throw new InvalidOperationException(
                $"The PIUGAME login form never rendered (HTTP {response?.Status}): {summary}");
        }
    }
}
