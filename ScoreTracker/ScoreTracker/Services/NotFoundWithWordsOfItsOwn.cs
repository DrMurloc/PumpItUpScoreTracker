namespace ScoreTracker.Web.Services;

public static class NotFoundWithWordsOfItsOwn
{
    public static void Answer(HttpResponse response)
    {
        response.OnStarting(() =>
        {
            response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        });
    }
}
