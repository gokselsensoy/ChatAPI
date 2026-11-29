using Application.Abstractions.QueryRepositories;
using Application.Features.BranchPolls.DTOs;
using MediatR;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.BranchPolls.Queries.GetBranchPolls
{
    public class GetBranchPollsQueryHandler : IRequestHandler<GetBranchPollsQuery, List<BranchPollDto>>
    {
        private readonly IBranchPollQueryRepository _branchPollQueryRepository;

        public GetBranchPollsQueryHandler(IBranchPollQueryRepository branchPollQueryRepository)
        {
            _branchPollQueryRepository = branchPollQueryRepository;
        }

        public async Task<List<BranchPollDto>> Handle(
            GetBranchPollsQuery request,
            CancellationToken cancellationToken)
        {
            return await _branchPollQueryRepository.GetActivePollsByBranchIdAsync(
                request.BranchId,
                request.UserId,
                cancellationToken);
        }
    }
}
