using System.Globalization;
using MediatR;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Contracts.Commands;
using ScoreTracker.ChartComments.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Translations.Contracts;
using ScoreTracker.Web.Services.Contracts;

namespace ScoreTracker.Web.Services;

public sealed class ChartTalk(IMediator mediator, ICurrentUserAccessor currentUser, IUiSettingsAccessor uiSettings,
    Guid chartId)
{
    private const int AtOnce = 20;
    private const int AtOnceAroundOne = 500;
    private const string ReadInSettingKey = "Comments__ReadIn";

    private int _take = AtOnce;
    private (CommentAudience Audience, CommentSort Sort, int Take)? _asked;
    private int _questions;
    private bool _knowsTheLanguage;

    public CommentPageRecord Page { get; private set; } = new(Array.Empty<CommentRecord>(), 0, false);

    public IReadOnlyList<CommentScopeRecord> Scopes { get; private set; } = Array.Empty<CommentScopeRecord>();

    public CommentConsentRecord Consent { get; private set; } = new(false, false);

    public CommentAudience Audience { get; private set; } = CommentAudience.Public;

    public CommentSort Sort { get; private set; } = CommentSort.Top;

    public string? ReadIn { get; private set; }

    public bool IsNotes => Audience.IsPrivate;

    public bool MayPostHere => Scopes.FirstOrDefault(s => s.Audience == Audience)?.CanPost ?? true;

    public bool IsAskedFor => _asked == (Audience, Sort, _take);

    public IReadOnlyList<string> ReadInLocales =>
        Page.TranslationOffered || Page.Roots.SelectMany(root => root.Replies.Prepend(root))
            .Any(comment => comment.Translation is { AvailableLocales.Count: > 0 })
            ? TranslationTarget.All.Prepend(TranslationTarget.Pivot)
                .OrderBy(locale => locale, StringComparer.Ordinal)
                .ToArray()
            : Array.Empty<string>();

    public void ComeFor(Guid? comment, CommentAudience? audience)
    {
        Audience = audience ?? Audience;
        if (comment != null) _take = AtOnceAroundOne;
    }

    public async Task MeetTheReaderAsync(CommentAudience? handedOver)
    {
        if (!_knowsTheLanguage)
        {
            _knowsTheLanguage = true;
            var stored = await uiSettings.GetSetting(ReadInSettingKey);
            ReadIn = string.IsNullOrWhiteSpace(stored) ? null : stored;
        }

        if (Scopes.Count > 0 || !currentUser.IsLoggedIn) return;
        Scopes = await mediator.Send(new GetMyCommentScopesQuery());
        if (handedOver is { Kind: CommentAudienceKind.Community, CommunityId: { } community } audience &&
            currentUser.User.IsAdmin && Scopes.All(s => s.Audience != audience))
        {
            var names = await mediator.Send(new GetCommunityNamesQuery(new[] { community }));
            var label = names.TryGetValue(community, out var name) ? name : Name.From("Community");
            Scopes = Scopes.Append(new CommentScopeRecord(audience, label, CanPost: false)).ToArray();
        }
    }

    public async Task ReadAsync()
    {
        var question = ++_questions;
        _asked = (Audience, Sort, _take);
        var consent = await mediator.Send(new GetCommentConsentQuery(Audience));
        if (question != _questions) return;
        var page = await mediator.Send(new GetChartCommentsQuery(chartId, Audience, Sort, _take,
            CultureInfo.CurrentUICulture.Name, ReadIn));
        if (question == _questions) (Consent, Page) = (consent, page);
    }

    public Task TurnToAsync(CommentAudience audience)
    {
        Audience = audience;
        _take = AtOnce;
        if (audience.IsPrivate) Sort = CommentSort.Newest;
        return ReadAsync();
    }

    public Task SortByAsync(CommentSort sort)
    {
        Sort = sort;
        return ReadAsync();
    }

    public Task ReadMoreAsync()
    {
        _take += AtOnce;
        return ReadAsync();
    }

    public async Task ReadInAsync(string? locale)
    {
        ReadIn = locale;
        await uiSettings.SetSetting(ReadInSettingKey, locale ?? string.Empty);
        await ReadAsync();
    }

    public Task<string?> WordsOfAsync(Guid comment)
    {
        return mediator.Send(new GetMyCommentTextQuery(comment));
    }

    public Task PostAsync(string text)
    {
        return mediator.Send(new PostCommentCommand(chartId, Audience, text));
    }

    public Task AnswerAsync(Guid comment, string text)
    {
        return mediator.Send(new ReplyToCommentCommand(comment, text));
    }

    public Task EditAsync(Guid comment, string text)
    {
        return mediator.Send(new EditCommentCommand(comment, text));
    }

    public Task DeleteAsync(Guid comment)
    {
        return mediator.Send(new DeleteCommentCommand(comment));
    }

    public Task RemoveAsync(Guid comment)
    {
        return mediator.Send(new RemoveCommentCommand(comment));
    }

    public Task VoteAsync(Guid comment, bool isHelpful)
    {
        return mediator.Send(new VoteOnCommentCommand(comment, isHelpful));
    }

    public Task ReportAsync(CommentRecord comment, CommentReportReason reason, bool readTheOriginal)
    {
        var viewed = comment.Translation is { BodyIsTranslated: true } translation && !readTheOriginal
            ? translation.BodyLocale
            : null;
        return mediator.Send(new ReportCommentCommand(comment.Id, reason, viewed));
    }

    public Task AgreeAsync(bool showsWhoTheyAre)
    {
        return mediator.Send(new AcceptCommentTermsCommand(showsWhoTheyAre));
    }
}
