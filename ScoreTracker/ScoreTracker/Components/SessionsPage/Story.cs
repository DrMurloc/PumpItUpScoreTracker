using Microsoft.AspNetCore.Components;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services.Theming;

namespace ScoreTracker.Web.Components.SessionsPage;

public abstract record Story(SessionsAnswers Answers);

public sealed record CardStory(SessionsAnswers Answers, Built Card) : Story(Answers);

public sealed record TowerStory(SessionsAnswers Answers, Tower Tower) : Story(Answers);

public sealed record NumberStory(SessionsAnswers Answers, SkylineNumber Number) : Story(Answers);

public sealed record StoryAround(LaterAnswers Later, ScoreColorSettings Colors, EventCallback<ChartOfAStory> OnChart, EventCallback<SkylineSession> OnSession);

public sealed record ChartOfAStory(Chart Chart, IEnumerable<SessionPlay>? Among);

public sealed record StorySession(SkylineSession Session, string Words, string? Note = null);

public sealed record StoryRow(SessionPlay Play, string Note)
{
    public string? Gain { get; init; }

    public bool IsFirst { get; init; }
}
