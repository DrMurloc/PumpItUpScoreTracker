using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;

namespace ScoreTracker.OfficialMirror.Application;

internal sealed class PlayerIdentitySaga :
    IRequestHandler<AcceptRenameProposalCommand>,
    IRequestHandler<DismissRenameProposalCommand>,
    IRequestHandler<GetRenameProposalsQuery, IReadOnlyList<RenameProposalRecord>>,
    IConsumer<AccountsMergedEvent>
{
    private static readonly SemaphoreSlim MergeGate = new(1, 1);

    private readonly IBus _bus;
    private readonly IOfficialPlayerIdentityRepository _identity;
    private readonly ILogger _logger;

    public PlayerIdentitySaga(IOfficialPlayerIdentityRepository identity, ILogger<PlayerIdentitySaga> logger,
        IBus bus)
    {
        _identity = identity;
        _logger = logger;
        _bus = bus;
    }

    public Task Handle(AcceptRenameProposalCommand request, CancellationToken cancellationToken) =>
        Merge(request.ProposalId,
            request.Unattended ? ProposalStatuses.AutoAccepted : ProposalStatuses.Accepted,
            cancellationToken);

    private async Task Merge(int proposalId, string resolution, CancellationToken cancellationToken)
    {
        await MergeGate.WaitAsync(cancellationToken);
        try
        {
            var proposal = await _identity.GetProposal(proposalId, cancellationToken);
            if (proposal is { Status: ProposalStatuses.Pending, NewPlayerId: { } newPlayerId })
                await Merge(proposal, newPlayerId, resolution, cancellationToken);
            else
                _logger.LogWarning("Rename finding {ProposalId} is not a pending pair; nothing merged", proposalId);
        }
        finally
        {
            MergeGate.Release();
        }
    }

    private async Task Merge(RenameProposal proposal, int newPlayerId, string resolution,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Merging {Old} into {New} (finding {ProposalId})", proposal.OldUsername,
            proposal.NewUsername, proposal.Id);
        MergeOutcome outcome;
        try
        {
            outcome = await _identity.MergePlayers(proposal.OldPlayerId, newPlayerId, cancellationToken);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _logger.LogError(e,
                "Merging {Old} into {New} failed; the weeks that moved stay, and finding {ProposalId} still waits",
                proposal.OldUsername, proposal.NewUsername, proposal.Id);
            throw;
        }

        if (outcome != MergeOutcome.Merged)
        {
            _logger.LogWarning("Refused to merge {Old} into {New} ({Outcome}); finding {ProposalId} dismissed",
                proposal.OldUsername, proposal.NewUsername, outcome, proposal.Id);
            await _identity.SetProposalStatus(proposal.Id, ProposalStatuses.Dismissed, cancellationToken);
            return;
        }

        await _identity.SetProposalStatus(proposal.Id, resolution, cancellationToken);
        if (proposal is { Mix: { } mix, NewUsername: { } newUsername })
            await _bus.Publish(new OfficialPlayerRenamedEvent(mix, proposal.OldUsername, newUsername),
                cancellationToken);
        _logger.LogInformation("Merged {Old} into {New} ({Resolution}, finding {ProposalId})",
            proposal.OldUsername, proposal.NewUsername, resolution, proposal.Id);
    }

    public async Task Handle(DismissRenameProposalCommand request, CancellationToken cancellationToken)
    {
        var proposal = await _identity.GetProposal(request.ProposalId, cancellationToken);
        if (proposal == null || proposal.Status != ProposalStatuses.Pending) return;

        await _identity.SetProposalStatus(proposal.Id, ProposalStatuses.Dismissed, cancellationToken);
    }

    public async Task<IReadOnlyList<RenameProposalRecord>> Handle(GetRenameProposalsQuery request,
        CancellationToken cancellationToken)
    {
        return (await _identity.GetFindings(request.Mix, request.UnresolvedOnly, cancellationToken))
            .Select(p => new RenameProposalRecord(p.Id, p.OldUsername, p.NewUsername, p.Verdict, p.Status,
                p.Evidence.OldPlacements, p.Evidence.BoardsPresent, p.Evidence.ExactNonPgMatches,
                p.Evidence.ExactPerfectGames, p.Evidence.RunnerUpExactMatches, p.Evidence.SuspiciousAbsences,
                p.Evidence.AvatarMatched))
            .ToArray();
    }

    public async Task Consume(ConsumeContext<AccountsMergedEvent> context)
    {
        await _identity.RelinkUser(context.Message.RetiredUserId, context.Message.SurvivorUserId,
            context.CancellationToken);
    }
}
