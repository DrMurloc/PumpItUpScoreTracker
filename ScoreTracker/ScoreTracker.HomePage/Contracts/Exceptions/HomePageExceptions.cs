namespace ScoreTracker.HomePage.Contracts.Exceptions;

[ExcludeFromCodeCoverage]
public sealed class HomePageCapReachedException : Exception
{
    public HomePageCapReachedException(string message) : base(message)
    {
    }
}

[ExcludeFromCodeCoverage]
public sealed class HomePageNotFoundException : Exception
{
    public HomePageNotFoundException(string message) : base(message)
    {
    }
}

[ExcludeFromCodeCoverage]
public sealed class HomePageValidationException : Exception
{
    public HomePageValidationException(string message) : base(message)
    {
    }
}
