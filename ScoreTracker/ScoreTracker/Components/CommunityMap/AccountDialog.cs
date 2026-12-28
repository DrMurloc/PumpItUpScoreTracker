using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.CommunityMap;

public abstract class AccountDialog : ComponentBase
{
    private bool _isSaving;

    [Inject] protected IMediator Mediator { get; set; } = null!;

    [Inject] protected Toasts Toasts { get; set; } = null!;

    [Inject] private ICurrentUserAccessor CurrentUser { get; set; } = null!;

    [Inject] private IJSRuntime Browser { get; set; } = null!;

    [Inject] private ILogger<AccountDialog> Log { get; set; } = null!;

    [Inject] private IStringLocalizer<App> Words { get; set; } = null!;

    protected bool IsOpen { get; set; }

    protected async Task<User?> SaveAsync(Func<User, User> change)
    {
        if (_isSaving) return null;
        _isSaving = true;
        User? saved = null;
        try
        {
            var isSaved = await TryAsync(async () =>
            {
                var me = await Mediator.Send(new GetUserByIdQuery(CurrentUser.User.Id)) ?? CurrentUser.User;
                saved = change(me);
                await Mediator.Send(new UpdateUserCommand(saved.Name, saved.IsPublic, saved.Country, saved.State == me.State ? null : new StatePick(saved.State)));
            });
            if (!isSaved) return null;
        }
        finally
        {
            _isSaving = false;
        }

        CurrentUser.SetScopedUser(saved!);
        _ = RefreshSignInAsync();
        return saved;
    }

    protected async Task<bool> TryAsync(Func<Task> save)
    {
        try
        {
            await save();
            return true;
        }
        catch (Exception problem)
        {
            Log.LogError(problem, "The account was not saved from the community map");
            Toasts.Fail(Words["Something went wrong."]);
            return false;
        }
    }

    private async Task RefreshSignInAsync()
    {
        try
        {
            await Browser.RefreshSignInAsync();
        }
        catch (Exception problem)
        {
            Log.LogWarning(problem, "The sign-in was not refreshed after a save from the community map");
        }
    }
}
