using System.Security.Cryptography;
using MediatR;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Web.Services.Contracts;

namespace ScoreTracker.Web.Services;

public sealed class UiSettingsAccessor : IUiSettingsAccessor
{
    private const string MixKey = IUiSettingsAccessor.MixSettingKey;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IMediator _mediator;
    private readonly ShellContext _shell;
    private readonly ProtectedLocalStorage _browserStorage;

    public UiSettingsAccessor(IMediator mediator, ICurrentUserAccessor currentUser,
        ProtectedLocalStorage browserStorage, ShellContext shell)
    {
        _mediator = mediator;
        _currentUser = currentUser;
        _browserStorage = browserStorage;
        _shell = shell;
    }

    public async Task<MixEnum> GetSelectedMix(CancellationToken cancellationToken = default)
    {
        if (_shell.CurrentMix is { } resolved) return resolved;

        if (!_currentUser.IsLoggedIn) return IUiSettingsAccessor.DefaultMix;

        var settings = await _mediator.Send(new GetUserUiSettingsQuery(), cancellationToken);
        return settings.TryGetValue(MixKey, out var saved) && Enum.TryParse<MixEnum>(saved, out var mix)
            ? mix
            : IUiSettingsAccessor.DefaultMix;
    }

    public async Task SetSelectedMix(MixEnum mix, CancellationToken cancellationToken = default)
    {
        await SetSetting(MixKey, mix.ToString(), cancellationToken);
    }

    public async Task<string?> GetSetting(string key, CancellationToken cancellationToken = default,
        Guid? userId = null)
    {
        if (userId != null || _currentUser.IsLoggedIn)
        {
            var setting = await _mediator.Send(new GetUserUiSettingsQuery(userId), cancellationToken);
            return setting.TryGetValue(key, out var value) ? value : null;
        }

        try
        {
            var browserValue = await OpenPage.AskAsync(() => _browserStorage.GetAsync<string>(key));
            return browserValue.Success ? browserValue.Value : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    public async Task SetSetting(string key, string value, CancellationToken cancellationToken = default)
    {
        if (_currentUser.IsLoggedIn)
        {
            await _mediator.Send(new SaveUserUiSettingCommand(key, value), cancellationToken);
            return;
        }

        await OpenPage.TellAsync(() => _browserStorage.SetAsync(key, value));
    }

    public async Task ClearSetting(string key, CancellationToken cancellationToken = default)
    {
        if (_currentUser.IsLoggedIn)
        {
            await _mediator.Send(new ClearUserUiSettingCommand(key), cancellationToken);
            return;
        }

        await OpenPage.TellAsync(() => _browserStorage.DeleteAsync(key));
    }
}