using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Branchs.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.Branchs.Queries.GetBranchUsers
{
    public class GetBranchUsersQueryHandler : IRequestHandler<GetBranchUsersQuery, PaginatedResponse<BranchUserListItemDto>>
    {
        private readonly IBranchQueryRepository _branchQueryRepository;
        private readonly IPresenceService _presenceService;

        public GetBranchUsersQueryHandler(
            IBranchQueryRepository branchQueryRepository,
            IPresenceService presenceService)
        {
            _branchQueryRepository = branchQueryRepository;
            _presenceService = presenceService;
        }

        public async Task<PaginatedResponse<BranchUserListItemDto>> Handle(
            GetBranchUsersQuery request,
            CancellationToken cancellationToken)
        {
            var canManage = await _branchQueryRepository.CanUserManageBranchAsync(
                request.ActingUserId,
                request.BranchId,
                cancellationToken);

            if (!canManage)
                throw new UnauthorizedAccessException("Bu şubenin kullanıcı listesini görüntüleme yetkiniz yok.");

            var pagination = new PaginatedRequest
            {
                PageNumber = request.PageNumber,
                PageSize = request.PageSize
            };

            var response = await _branchQueryRepository.GetBranchUsersAsync(
                request.BranchId,
                request.Filter,
                request.SearchTerm,
                pagination,
                cancellationToken);

            if (response.Items.Count > 0)
            {
                var onlineMap = _presenceService.GetOnlineStatus(response.Items.Select(x => x.UserId));
                foreach (var item in response.Items)
                {
                    item.IsOnline = onlineMap.TryGetValue(item.UserId, out var isOnline) && isOnline;
                }
            }

            return response;
        }
    }
}
