using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.WebUtilities;

namespace ScoreTracker.Web.Middleware;

public sealed partial class WhyRefused : IAlwaysRunResultFilter
{
    private const int Longest = 300;
    private static readonly object Words = new();

    public static void Say(HttpContext context, string? words)
    {
        if (!string.IsNullOrWhiteSpace(words)) context.Items.TryAdd(Words, words);
    }

    public static string Of(HttpContext context, int status)
    {
        if (status is < StatusCodes.Status400BadRequest or >= StatusCodes.Status500InternalServerError) return string.Empty;
        var words = Quoted().Replace(context.Items[Words] as string ?? ReasonPhrases.GetReasonPhrase(status), "'…'").ReplaceLineEndings(" ");
        return words.Length <= Longest ? words : words[..Longest];
    }

    public void OnResultExecuting(ResultExecutingContext context)
    {
        Say(context.HttpContext, (context.Result as ObjectResult)?.Value switch
        {
            string words => words,
            ProblemDetails problem => $"{problem.Title} {problem.Detail}".Trim(),
            _ => null
        });
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }

    [GeneratedRegex(@"(?<!\w)'[^']*'")]
    private static partial Regex Quoted();
}
