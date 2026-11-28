using ScoreTracker.Domain.Models;

namespace ScoreTracker.Web.Accessors;

public sealed class AmbientUserContext
{
    public User? User { get; set; }
}
