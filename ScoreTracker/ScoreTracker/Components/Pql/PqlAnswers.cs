using MediatR;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Pql;

public sealed class PqlAnswers(IMediator mediator, IStringLocalizer<App> L, IReadOnlyCollection<MixEnum> mixes, Guid? userId, bool everyMix,
    bool needsThePlayer = false, string? plainSearch = null, Listed of = Listed.Charts)
{
    private readonly IReadOnlyList<PqlReadersWord> _fields = PqlFieldWords.OfTheReader(L, everyMix);

    public IReadOnlyCollection<MixEnum> Mixes { get; } = mixes;

    public Guid? UserId { get; } = userId;

    public string? PlainSearch { get; } = plainSearch;

    public PqlWords Words { get; } = new(L, mixes, everyMix);

    public bool AreFor(IReadOnlyCollection<MixEnum> asked, Guid? reader)
    {
        return reader == UserId && asked.SequenceEqual(Mixes);
    }

    public Task<PqlHelp> AskAsync(FilterQuestion question, bool cameByLink, CancellationToken cancellationToken)
    {
        return mediator.Send(new GetPqlHelpQuery(Mixes, UserId, question.Text, question.Caret)
        {
            Before = question.Before,
            Pressed = question.Pressed is { } pressed ? new PqlHelpPlace(pressed.From, pressed.To) : null,
            Asked = question.Wish switch
            {
                FilterWish.Next => PqlWish.WhatComesNext,
                FilterWish.List => PqlWish.List,
                FilterWish.Run => PqlWish.Charts,
                _ => PqlWish.WhatFits
            },
            IsFinger = question.Finger,
            Open = question.Open,
            Recent = question.Recent,
            Search = question.Search,
            Opened = question.Opened,
            Fields = _fields,
            CameByLink = cameByLink,
            OffersEveryMix = everyMix,
            NeedsThePlayer = needsThePlayer,
            PlainSearch = PlainSearch,
            Of = of
        }, cancellationToken);
    }

    public Task<PqlHelp> LookAtAsync(string filter)
    {
        return mediator.Send(new GetPqlHelpQuery(Mixes, UserId, filter) { NeedsThePlayer = needsThePlayer });
    }

    public Task<PqlHelp> JoinAsync(string filter, string more)
    {
        return mediator.Send(new GetPqlHelpQuery(Mixes, UserId, filter) { Add = more, NeedsThePlayer = needsThePlayer });
    }
}
