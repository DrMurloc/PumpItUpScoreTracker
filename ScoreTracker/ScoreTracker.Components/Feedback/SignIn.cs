namespace ScoreTracker.Components;

internal static class SignIn
{
    public static string ThenBackTo(string? address) => address == null ? "/Login" : $"/Login?returnUrl={Uri.EscapeDataString(address)}";
}
