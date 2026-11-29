using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.Data.Persistence;

public interface IDbModelContribution
{
    void Contribute(ModelBuilder modelBuilder);
}
