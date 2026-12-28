using System.Security.Authentication;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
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
    Menu,
    Sessions
}

public sealed record KeptLogin(bool IsKept, string Words);

public sealed record TwinAccount(Guid Id, string GameTag);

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
    public const string CardTagSetting = "PhoenixScoreUpload__LastGameTag";
    public const string CardsSetting = "PhoenixScoreUpload__GameCards";
    private const string ConsentSetting = "RememberPasswordConsent";
    private const string ConsentVersion = "1";

    private readonly List<RecordedPhoenixScore> _saved = [];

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

    public int MinutesLeft { get; private set; }

    public ImportFailure? Failure { get; private set; }

    public ImportStep? Step { get; private set; }

    public bool HasBeenHeard { get; private set; }

    public IReadOnlyList<RecordedPhoenixScore> Saved => _saved;

    public IReadOnlyList<GameCardRecord> Cards { get; private set; } = [];

    public GameCardRecord? Card { get; set; }

    public TwinAccount? Twin { get; private set; }

    public bool RunsOnAnotherMix { get; private set; }

    public bool IsOutOfDeepScans { get; private set; }

    public int Imported { get; private set; }

    public bool HasTypedLogin => !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password);

    public bool HasTypedAnything => Username.Length + Password.Length > 0;

    public string Result => Imported > 0 ? l["Imported {0} new scores", Imported] : l["No new scores found"];

    public string SessionAddress => $"/Player/{currentUser.User.Id}/Sessions";

    private bool IsAWidget => _place == ImportPlace.Widget;

    public IDisposable Follow(ImportPlace place, Func<Func<Task>, Task> onScreen)
    {
        _place = place;
        var topic = UiTopics.User(currentUser.User.Id);
        return new Subscriptions(
            hub.Subscribe<ImportStatusUpdatedEvent>(topic, e => HearsOf(e.Mix) ? onScreen(() => Hear(e)) : HearElsewhere(e.Status != Finished, onScreen)),
            hub.Subscribe<ImportStatusErrorEvent>(topic, e => HearsOf(e.Mix) ? onScreen(() => Hear(e)) : HearElsewhere(false, onScreen)),
            hub.Subscribe<ImportStarted>(topic, e => place != ImportPlace.Menu && e.Mix == Mix ? onScreen(HearThatItRuns) : Task.CompletedTask),
            hub.Subscribe<ImportCredentialChanged>(topic, news =>
            {
                _ = onScreen(HearOfTheSavedLogin);
                return Task.CompletedTask;
            }));
    }

    public void WorkOn(MixEnum? mix)
    {
        Mix = mix;
        Stage = ImportStage.Ready;
        SayNothing();
    }

    public void FindItRunning()
    {
        if (Stage == ImportStage.Ready && !HasBeenHeard) Run();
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

    public Task<string?> ReadKeptCard()
    {
        return settings.GetSetting(CardTagSetting);
    }

    public async Task<IReadOnlyList<GameCardRecord>> ReadKeptCards()
    {
        return (await ReadAllKeptCards()).GetValueOrDefault(Mix!.Value) ?? [];
    }

    public async Task Choose(GameCardRecord card)
    {
        await settings.SetSetting(CardSetting, card.Id);
        await settings.SetSetting(CardTagSetting, card.GameTag);
        Twin = null;
        if (string.IsNullOrWhiteSpace(card.GameTag)) return;
        var twin = (await mediator.Send(new GetUsersByGameTagQuery(card.GameTag)))
            .FirstOrDefault(user => user.Id != currentUser.User.Id);
        if (twin != null) Twin = new TwinAccount(twin.Id, card.GameTag);
    }

    public async Task LookElsewhere()
    {
        var refusal = await mediator.Send(new GetImportRefusalQuery(currentUser.User.Id, Mix!.Value));
        RunsOnAnotherMix = Stage != ImportStage.Running && refusal?.Outcome == ImportStartOutcome.AlreadyRunning;
    }

    public Task<ImportStartOutcome?> StartWithSavedLogin()
    {
        return StartWithSavedLogin(ImportKind.Standard);
    }

    public async Task<ImportStartOutcome?> StartWithSavedLogin(ImportKind kind)
    {
        if (!Begin()) return null;
        if (await device.Read() is { } saved)
            return await Start(new StoredCredentialSource(saved.KeyId, saved.Ciphertext), kind);
        await ReadSavedLogin();
        Stage = ImportStage.Ready;
        return null;
    }

    public Task<ImportStartOutcome?> StartWithTypedLogin()
    {
        return StartWithTypedLogin(ImportKind.Standard);
    }

    public async Task<ImportStartOutcome?> StartWithTypedLogin(ImportKind kind)
    {
        if (!Begin()) return null;
        var (username, password) = (Username, Password);
        if (_place == ImportPlace.Sessions && !await KnowsTheCard(username, password)) return null;
        var outcome = await Start(new TypedCredentialSource(username, password), kind);
        if (outcome != ImportStartOutcome.Started) return outcome;
        if (Remembers) await KeepWhileItRuns(username, password);
        if (!IsAWidget && (username, password) == (Username, Password)) DropTypedLogin();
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
        Cards = [];
        Card = null;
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
        _saved.Clear();
        Step = null;
        HasBeenHeard = false;
        Status = l["Starting import…"];
        Stage = ImportStage.Running;
    }

    private void SayNothing()
    {
        CouldNotUnlock = IsOutOfDeepScans = false;
        Error = Refusal = null;
        Failure = null;
    }

    private async Task<ImportStartOutcome?> Start(ImportCredentialSource login, ImportKind kind)
    {
        var mix = Mix!.Value;
        var card = await settings.GetSetting(CardSetting) ?? "";
        var cardTag = await settings.GetSetting(CardTagSetting) ?? "";
        var recordsBroken = await brokenScores.AppliesTo(mix);
        try
        {
            var result = kind == ImportKind.Standard
                ? await mediator.Send(new StartOfficialImportCommand(login, mix, card, cardTag, recordsBroken,
                    ChecksLogin: !IsAWidget))
                : Told(await mediator.Send(new StartImportCheckCommand(login, mix, card, cardTag,
                    kind == ImportKind.DeepScan, recordsBroken, ChecksLogin: !IsAWidget)));
            if (result == null) return null;
            if (result.Outcome == ImportStartOutcome.Started) await TellThatItRuns(mix);
            else Refuse(result);
            return result.Outcome;
        }
        catch (Exception e) when (!IsAWidget && IsOutOfReach(e))
        {
            SayThatItCannotBeReached(e);
            return null;
        }
    }

    private ImportStartResult? Told(ImportCheckStartResult check)
    {
        IsOutOfDeepScans = check.Outcome == ImportCheckStartOutcome.NoDeepScansLeft;
        if (IsOutOfDeepScans) Stage = ImportStage.Ready;
        return check.Outcome switch
        {
            ImportCheckStartOutcome.Started => new ImportStartResult(ImportStartOutcome.Started),
            ImportCheckStartOutcome.CredentialUnlockFailed => new ImportStartResult(ImportStartOutcome.CredentialUnlockFailed),
            ImportCheckStartOutcome.InvalidCredentials => new ImportStartResult(ImportStartOutcome.InvalidCredentials),
            ImportCheckStartOutcome.AlreadyRunning => new ImportStartResult(ImportStartOutcome.AlreadyRunning),
            ImportCheckStartOutcome.CoolingDown => new ImportStartResult(ImportStartOutcome.CoolingDown, check.RetryAfter),
            _ => null
        };
    }

    private async Task<bool> KnowsTheCard(string username, string password)
    {
        try
        {
            if (Cards.Count == 0)
            {
                var found = await CardsOf(username, password);
                if (found.Count > 0) await KeepCards(found);
                var kept = await settings.GetSetting(CardSetting);
                if (found.Any(card => card.Id == kept)) return true;
                Cards = found;
                Card = Cards.FirstOrDefault(card => card.IsActive) ?? Cards.FirstOrDefault();
                if (Cards.Count > 1)
                {
                    Stage = ImportStage.Ready;
                    return false;
                }
            }

            if (Card is { } picked) await Choose(picked);
            return true;
        }
        catch (InvalidCredentialException e) when (e.InnerException is not HttpRequestException)
        {
            Refuse(new ImportStartResult(ImportStartOutcome.InvalidCredentials));
            return false;
        }
        catch (Exception e) when (IsOutOfReach(e))
        {
            SayThatItCannotBeReached(e);
            return false;
        }
    }

    private async Task<IReadOnlyList<GameCardRecord>> CardsOf(string username, string password)
    {
        try
        {
            return (await mediator.Send(new GetGameCardsQuery(username, password, Mix!.Value))).ToArray();
        }
        catch (Exception e) when (e is NoGameAccountAssociatedException or InvalidCredentialException { InnerException: NoGameAccountAssociatedException })
        {
            return [];
        }
    }

    private async Task KeepCards(IReadOnlyList<GameCardRecord> found)
    {
        var all = await ReadAllKeptCards();
        all[Mix!.Value] = found;
        await settings.SetSetting(CardsSetting, JsonSerializer.Serialize(all));
    }

    private async Task<Dictionary<MixEnum, IReadOnlyList<GameCardRecord>>> ReadAllKeptCards()
    {
        return await settings.GetSetting(CardsSetting) is { Length: > 0 } kept
            ? JsonSerializer.Deserialize<Dictionary<MixEnum, IReadOnlyList<GameCardRecord>>>(kept)!
            : [];
    }

    private static bool IsOutOfReach(Exception e)
    {
        return e is HttpRequestException or OperationCanceledException or InvalidCredentialException;
    }

    private void SayThatItCannotBeReached(Exception e)
    {
        logger.LogError("Signing in to import failed: {Kind}", e.GetBaseException().GetType().Name);
        Stage = ImportStage.Ready;
        Error = l["Could not reach PIUGAME, try again later"];
        Failure = ImportFailure.OfficialSite;
    }

    private void Refuse(ImportStartResult result)
    {
        Stage = ImportStage.Ready;
        switch (result.Outcome)
        {
            case ImportStartOutcome.InvalidCredentials:
                Error = l["Invalid username or password."];
                Failure = ImportFailure.SignInRefused;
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
                MinutesLeft = ImportCooldown.MinutesLeft(result.RetryAfter);
                Refusal = l["You can import again in {0} min.", MinutesLeft];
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
        return IsAWidget ? Task.CompletedTask : Tell(user => new ImportStarted(user, mix));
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

    private Task HearElsewhere(bool isRunning, Func<Func<Task>, Task> onScreen)
    {
        if (_place != ImportPlace.Sessions || RunsOnAnotherMix == isRunning) return Task.CompletedTask;
        return onScreen(() =>
        {
            RunsOnAnotherMix = isRunning;
            return Task.CompletedTask;
        });
    }

    private Task Hear(ImportStatusUpdatedEvent news)
    {
        if (!IsAWidget && Stage != ImportStage.Running) Run();
        RunsOnAnotherMix = false;
        HasBeenHeard = true;
        Status = news.Status;
        Step = news.Step ?? Step;
        _saved.AddRange(news.Scores);
        Imported += news.Scores.Count();
        if (news.Status == Finished) Stage = news.Mix == Mix ? ImportStage.Done : ImportStage.Ready;
        return Task.CompletedTask;
    }

    private Task Hear(ImportStatusErrorEvent news)
    {
        SayNothing();
        RunsOnAnotherMix = false;
        HasBeenHeard = true;
        Error = news.Error;
        Failure = news.Failure;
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
