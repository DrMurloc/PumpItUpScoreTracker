namespace ScoreTracker.Domain.SecondaryPorts;

public interface IAccountProofReader
{
    bool HasProof(Guid proverUserId, Guid provenUserId);
}
