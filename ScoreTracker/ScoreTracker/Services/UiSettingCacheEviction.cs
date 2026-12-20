using MediatR;
using MediatR.Pipeline;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Commands;

namespace ScoreTracker.Web.Services;

public sealed class UiSettingCacheEviction :
    IRequestPostProcessor<SaveUserUiSettingCommand, Unit>,
    IRequestPostProcessor<ClearUserUiSettingCommand, Unit>
{
    private readonly IMemoryCache _cache;
    private readonly ICurrentUserAccessor _currentUser;

    public UiSettingCacheEviction(IMemoryCache cache, ICurrentUserAccessor currentUser)
    {
        _cache = cache;
        _currentUser = currentUser;
    }

    public Task Process(ClearUserUiSettingCommand request, Unit response, CancellationToken cancellationToken)
    {
        return Evict();
    }

    public Task Process(SaveUserUiSettingCommand request, Unit response, CancellationToken cancellationToken)
    {
        return Evict();
    }

    private Task Evict()
    {
        if (_currentUser.IsLoggedIn)
            _cache.Remove(ShellModelFactory.SettingsCacheKey(_currentUser.User.Id));

        return Task.CompletedTask;
    }
}
