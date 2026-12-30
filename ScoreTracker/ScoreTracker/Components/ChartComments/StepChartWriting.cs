using Microsoft.AspNetCore.Components;
using ScoreTracker.ChartComments.Contracts;

namespace ScoreTracker.Web.Components.ChartComments;

public sealed record StepChartWriting(string Second, CommentScopeRecord? Audience, bool IsNote, bool MayPost,
    CommentConsentRecord Consent, EventCallback<string> OnPost, EventCallback<bool> OnAgree, EventCallback OnCancel);

public sealed record StepChartLeaving(string? Url, EventCallback OnStay);
