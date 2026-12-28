using MediatR;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Pql;

public sealed class PqlAnswers(IMediator mediator, IStringLocalizer<App> L, MixEnum mix, Guid? userId)
{
    private readonly IReadOnlyList<PqlReadersWord> _fields = PqlFieldWords.OfTheReader(L);

    public MixEnum Mix { get; } = mix;

    public Guid? UserId { get; } = userId;

    public PqlWords Words { get; } = new(L, mix);

    public Task<PqlHelp> AskAsync(FilterQuestion question, bool cameByLink, CancellationToken cancellationToken)
    {
        return mediator.Send(new GetPqlHelpQuery(Mix, UserId, question.Text, question.Caret)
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
            CameByLink = cameByLink
        }, cancellationToken);
    }

    public Task<PqlHelp> LookAtAsync(string filter)
    {
        return mediator.Send(new GetPqlHelpQuery(Mix, UserId, filter));
    }

    public Task<PqlHelp> JoinAsync(string filter, string more)
    {
        return mediator.Send(new GetPqlHelpQuery(Mix, UserId, filter) { Add = more });
    }
}
