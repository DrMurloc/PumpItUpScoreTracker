using System.Security.Authentication;
using MediatR;
using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.Contracts;
using ScoreTracker.Web.Services.UiNotifications;

namespace ScoreTracker.Web.Services;

public enum ImportStage
{
    Ready,
    Running,
    Done
}

public enum ImportPlace
{
    Widget,
    Menu
}

public sealed record KeptLogin(bool IsKept, string Words);

public sealed class ScoreImport(
    IMediator mediator,
    ICurrentUserAccessor currentUser,
    IImportCredentialClientStore device,
    IUiSettingsAccessor settings,
    BrokenScorePreference brokenScores,
    IUiNotificationHub hub,
    IStringLocalizer<App> l,
    ILogger<ScoreImport> logger)
{
    private const string Finished = "Charts finished saving";
    private const string GameTagSetting = "GameTag";
    private const string CardSetting = "PhoenixScoreUpload__LastGameId";
    private const string CardTagSetting = "PhoenixScoreUpload__LastGameTag";
    private const string ConsentSetting = "RememberPasswordConsent";
    private const string ConsentVersion = "1";

    private ImportPlace _place;
    private string? _errorBeforePress;

    public MixEnum? Mix { get; private set; }

    public ImportStage Stage { get; private set; }

    public bool HasRead { get; private set; }

    public bool HasSavedLogin { get; private set; }

    public string? GameTag { get; private set; }

    public string Username { get; set; } = "";

    public string Password { get; set; } = "";

    public bool Remembers { get; set; }

    public bool IsKeeping { get; private set; }

    public bool CouldNotUnlock { get; private set; }

    public string? Status { get; private set; }

    public string? Error { get; private set; }

    public string? Refusal { get; private set; }

    public int Imported { get; private set; }

    public bool HasTypedLogin => !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password);

    public bool HasTypedAnything => Username.Length + Password.Length > 0;

    public string Result => Imported > 0 ? l["Imported {0} new scores", Imported] : l["No new scores found"];

    public string SessionAddress => $"/Player/{currentUser.User.Id}/Sessions";

    public IDisposable Follow(ImportPlace place, Func<Func<Task>, Task> onScreen)
    {
        _place = place;
        var topic = UiTopics.User(currentUser.User.Id);
        return new Subscriptions(
            hub.Subscribe<ImportStatusUpdatedEvent>(topic, e => HearsOf(e.Mix) ? onScreen(() => Hear(e)) : Task.CompletedTask),
            hub.Subscribe<ImportStatusErrorEvent>(topic, e => HearsOf(e.Mix) ? onScreen(() => Hear(e)) : Task.CompletedTask),
            hub.Subscribe<ImportStarted>(topic, e => place == ImportPlace.Widget && e.Mix == Mix ? onScreen(HearThatItRuns) : Task.CompletedTask),
            hub.Subscribe<ImportCredentialChanged>(topic, _ => onScreen(HearOfTheSavedLogin)));
    }

    public void WorkOn(MixEnum? mix)
    {
        Mix = mix;
        Stage = ImportStage.Ready;
        SayNothing();
    }

    public async Task LookForSavedLogin()
    {
        HasSavedLogin = await device.Read() != null;
    }

    public async Task ReadSavedLogin()
    {
        await LookForSavedLogin();
        GameTag = await settings.GetSetting(GameTagSetting);
        HasRead = true;
    }

    public async Task<ImportStartOutcome?> StartWithSavedLogin()
    {
        if (!Begin()) return null;
        if (await device.Read() is { } saved)
            return await Start(new StoredCredentialSource(saved.KeyId, saved.Ciphertext));
        await ReadSavedLogin();
        Stage = ImportStage.Ready;
        return null;
    }

    public async Task<ImportStartOutcome?> StartWithTypedLogin()
    {
        if (!Begin()) return null;
        var (username, password) = (Username, Password);
        var outcome = await Start(new TypedCredentialSource(username, password));
        if (outcome != ImportStartOutcome.Started) return outcome;
        if (Remembers) await KeepWhileItRuns(username, password);
        if (_place == ImportPlace.Menu && (username, password) == (Username, Password)) DropTypedLogin();
        return outcome;
    }

    public async Task<bool> MayRemember(Func<Task<bool>> explain)
    {
        if (await settings.GetSetting(ConsentSetting) == ConsentVersion) return true;
        if (!await explain()) return false;
        await settings.SetSetting(ConsentSetting, ConsentVersion);
        return true;
    }

    public async Task<KeptLogin?> KeepOnceTaken(MixEnum signInOn)
    {
        if (IsKeeping) return null;
        IsKeeping = true;
        var (username, password) = (Username, Password);
        var isTaken = false;
        try
        {
            isTaken = await SiteTakes(username, password, signInOn);
            if (!isTaken) return new KeptLogin(false, l["Invalid username or password."]);
            await Keep(username, password);
            Username = Password = "";
            return new KeptLogin(true, l["Password saved on this device"]);
        }
        catch (Exception e)
        {
            if (isTaken) LogNotKept(e);
            else
                logger.LogError("Signing in to store an import credential failed: {Kind}",
                    e.GetBaseException().GetType().Name);
            return new KeptLogin(false, l["Could not save your password"]);
        }
        finally
        {
            IsKeeping = false;
        }
    }

    public async Task ForgetHere()
    {
        await device.Clear();
        await Forgotten();
    }

    public async Task ForgetEverywhere()
    {
        await mediator.Send(new ForgetAllImportCredentialsCommand());
        await ForgetHere();
    }

    public void StartOver()
    {
        DropTypedLogin();
        SayNothing();
    }

    private void DropTypedLogin()
    {
        Username = Password = "";
        Remembers = false;
    }

    private bool Begin()
    {
        if (Stage == ImportStage.Running) return false;
        _errorBeforePress = Error;
        Run();
        return true;
    }

    private void Run()
    {
        SayNothing();
        Imported = 0;
        Status = l["Starting import…"];
        Stage = ImportStage.Running;
    }

    private void SayNothing()
    {
        CouldNotUnlock = false;
        Error = Refusal = null;
    }

    private async Task<ImportStartOutcome?> Start(ImportCredentialSource login)
    {
        var mix = Mix!.Value;
        var card = await settings.GetSetting(CardSetting) ?? "";
        var cardTag = await settings.GetSetting(CardTagSetting) ?? "";
        var recordsBroken = await brokenScores.AppliesTo(mix);
        try
        {
            var result = await mediator.Send(new StartOfficialImportCommand(login, mix, card, cardTag, recordsBroken,
                ChecksLogin: _place == ImportPlace.Menu));
            if (result.Outcome == ImportStartOutcome.Started) await TellThatItRuns(mix);
            else Refuse(result);
            return result.Outcome;
        }
        catch (Exception e) when (_place == ImportPlace.Menu &&
                                  e is HttpRequestException or OperationCanceledException or InvalidCredentialException)
        {
            logger.LogError("Signing in to import from the menu failed: {Kind}", e.GetBaseException().GetType().Name);
            Stage = ImportStage.Ready;
            Error = l["Could not reach PIUGAME, try again later"];
            return null;
        }
    }

    private void Refuse(ImportStartResult result)
    {
        Stage = ImportStage.Ready;
        switch (result.Outcome)
        {
            case ImportStartOutcome.InvalidCredentials:
                Error = l["Invalid username or password."];
                break;
            case ImportStartOutcome.CredentialUnlockFailed:
                HasSavedLogin = false;
                CouldNotUnlock = true;
                break;
            case ImportStartOutcome.AlreadyRunning:
                Error = _errorBeforePress;
                Refusal = l["An import is already running"];
                break;
            case ImportStartOutcome.CoolingDown:
                Error = _errorBeforePress;
                Refusal = l["You can import again in {0} min.", ImportCooldown.MinutesLeft(result.RetryAfter)];
                break;
        }
    }

    private async Task<bool> SiteTakes(string username, string password, MixEnum mix)
    {
        try
        {
            await mediator.Send(new GetGameCardsQuery(username, password, mix));
            return true;
        }
        catch (NoGameAccountAssociatedException)
        {
            return true;
        }
        catch (InvalidCredentialException e) when (e.InnerException is not HttpRequestException)
        {
            return e.InnerException is NoGameAccountAssociatedException;
        }
    }

    private async Task Keep(string username, string password)
    {
        var sealedLogin = await mediator.Send(new StoreImportCredentialCommand(username, password));
        await device.Write(new StoredCredentialBlob(sealedLogin.KeyId, sealedLogin.Ciphertext, 0));
        HasSavedLogin = true;
        await TellThatTheSavedLoginChanged();
    }

    private async Task KeepWhileItRuns(string username, string password)
    {
        try
        {
            await Keep(username, password);
        }
        catch (Exception e)
        {
            LogNotKept(e);
            Error = l["Could not save your password"];
        }
    }

    private void LogNotKept(Exception e)
    {
        logger.LogError(e, "Failed to store an import credential for the current user");
    }

    private Task Forgotten()
    {
        HasSavedLogin = false;
        Remembers = false;
        return TellThatTheSavedLoginChanged();
    }

    private Task TellThatTheSavedLoginChanged()
    {
        return Tell(user => new ImportCredentialChanged(user));
    }

    private Task TellThatItRuns(MixEnum mix)
    {
        return _place == ImportPlace.Menu ? Tell(user => new ImportStarted(user, mix)) : Task.CompletedTask;
    }

    private Task Tell<T>(Func<Guid, T> news)
    {
        if (!currentUser.IsLoggedIn) return Task.CompletedTask;
        var user = currentUser.User.Id;
        return hub.PublishAsync(UiTopics.User(user), news(user));
    }

    private bool HearsOf(MixEnum mix)
    {
        return _place == ImportPlace.Menu || mix == Mix;
    }

    private Task Hear(ImportStatusUpdatedEvent news)
    {
        if (_place == ImportPlace.Menu && Stage != ImportStage.Running) Run();
        Status = news.Status;
        Imported += news.Scores.Count();
        if (news.Status == Finished) Stage = news.Mix == Mix ? ImportStage.Done : ImportStage.Ready;
        return Task.CompletedTask;
    }

    private Task Hear(ImportStatusErrorEvent news)
    {
        SayNothing();
        Error = news.Error;
        Stage = ImportStage.Ready;
        return Task.CompletedTask;
    }

    private Task HearThatItRuns()
    {
        if (Stage != ImportStage.Running) Run();
        return Task.CompletedTask;
    }

    private async Task HearOfTheSavedLogin()
    {
        if (HasRead && Mix is { } mix && mix.HasOfficialSite()) await ReadSavedLogin();
        if (Stage == ImportStage.Ready) SayNothing();
    }

    private sealed class Subscriptions(params IDisposable[] all) : IDisposable
    {
        public void Dispose()
        {
            foreach (var each in all) each.Dispose();
        }
    }
}
