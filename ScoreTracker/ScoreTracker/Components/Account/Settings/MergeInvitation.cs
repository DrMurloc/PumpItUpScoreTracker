using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.Account.Settings;

public sealed class MergeInvitation(Guid? with, string? returnUrl = null)
{
    public Guid? With { get; } = with;

    public string? ReturnUrl { get; } = SignInReturnUrl.IsLocal(returnUrl) ? returnUrl : null;

    public string Address => AddressOf(With);

    public string AddressOf(Guid? other)
    {
        return SignInReturnUrl.Append(other is { } id ? $"/Account/Merge?with={id}" : "/Account/Merge", ReturnUrl);
    }
}
