namespace ScoreTracker.Domain.Exceptions
{
    [ExcludeFromCodeCoverage]
    public sealed class CommentNotAllowedException : Exception
    {
        public CommentNotAllowedException(string reason) : base(reason)
        {
        }
    }
}
