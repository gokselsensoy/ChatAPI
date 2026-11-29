using Application.Features.BranchPolls.DTOs;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Abstractions.QueryRepositories
{
    public interface IBranchPollQueryRepository
    {
        Task<List<BranchPollDto>> GetActivePollsByBranchIdAsync(
            Guid branchId,
            Guid currentUserId,
            CancellationToken cancellationToken = default);

        Task<PollVotesUpdatedPayload?> GetPollSnapshotAsync(
            Guid pollId,
            CancellationToken cancellationToken = default);
    }
}
