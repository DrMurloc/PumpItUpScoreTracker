using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.WebUtilities;

namespace ScoreTracker.Web.Middleware;

public sealed partial class WhyRefused : IAlwaysRunResultFilter
{
    private const int Longest = 300;
    private static readonly object Words = new();

    public static void Say(HttpContext context, params string?[] words)
    {
        var said = string.Join(' ', words.Where(each => !string.IsNullOrWhiteSpace(each)).Select(each => Quoted().Replace(each!, "'…'").ReplaceLineEndings(" ")));
        if (said.Length > 0) context.Items.TryAdd(Words, said);
    }

    public static string Of(HttpContext context, int status)
    {
        if (status is < StatusCodes.Status400BadRequest or >= StatusCodes.Status500InternalServerError) return string.Empty;
        var words = context.Items[Words] as string ?? ReasonPhrases.GetReasonPhrase(status);
        return words.Length <= Longest ? words : words[..Longest];
    }

    public void OnResultExecuting(ResultExecutingContext context)
    {
        Say(context.HttpContext, (context.Result as ObjectResult)?.Value switch
        {
            string words => [words],
            ProblemDetails problem => [problem.Title, problem.Detail],
            _ => []
        });
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }

    [GeneratedRegex(@"(?<!\w)'.*'(?!\w)", RegexOptions.Singleline)]
    private static partial Regex Quoted();
}
