using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

namespace ScoreTracker.Tests.Api.ToolGuides.ReceivingServer;

public abstract class ControllerBase : Microsoft.AspNetCore.Mvc.ControllerBase
{
    protected SetOnTheToolsPage _config => HttpContext.RequestServices.GetRequiredService<SetOnTheToolsPage>();

    protected HandledIds _seen => HttpContext.RequestServices.GetRequiredService<HandledIds>();

    protected SavedScores _store => HttpContext.RequestServices.GetRequiredService<SavedScores>();
}

public sealed record SetOnTheToolsPage(string Token, string VerificationSecret);

public sealed class HandledIds
{
    private readonly HashSet<string> _ids = [];

    public Task<bool> Has(string id) => Task.FromResult(_ids.Contains(id));

    public Task Add(string id)
    {
        _ids.Add(id);
        return Task.CompletedTask;
    }
}

public sealed class SavedScores
{
    public int? BreaksAfter { get; set; }

    public List<Guid> Charts { get; } = [];

    public List<string> AskLater { get; } = [];

    public Task Upsert(JsonElement change)
    {
        if (Charts.Count == BreaksAfter) throw new IOException("The disk is full");
        Charts.Add(change.GetProperty("chartId").GetGuid());
        return Task.CompletedTask;
    }

    public Task FetchLater(string next)
    {
        AskLater.Add(next);
        return Task.CompletedTask;
    }
}
