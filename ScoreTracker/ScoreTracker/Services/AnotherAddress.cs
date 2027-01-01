namespace ScoreTracker.Web.Services;

public static class AnotherAddress
{
    public static void Answer(HttpResponse response, string path)
    {
        response.StatusCode = StatusCodes.Status302Found;
        response.Headers.Location = new PathString(path).ToUriComponent();
    }
}
