using ScoreTracker.Components;
using ScoreTracker.Domain.Exceptions;

namespace ScoreTracker.Web.Components.ChartDetails;

public static class Refusals
{
    public static async Task SayWhereItWasPressed(Func<Task> send)
    {
        try
        {
            await send();
        }
        catch (CommentNotAllowedException refused)
        {
            throw new RefusedException(refused.Message);
        }
    }
}
