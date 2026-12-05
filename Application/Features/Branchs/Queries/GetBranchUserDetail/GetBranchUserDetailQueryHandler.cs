using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Branchs.DTOs;
using Application.Features.Branchs.Helpers;
using Domain.Entities;
using Domain.Enums;
using MediatR;

namespace Application.Features.Branchs.Queries.GetBranchUserDetail
{
    public class GetBranchUserDetailQueryHandler : IRequestHandler<GetBranchUserDetailQuery, BranchUserDetailDto>
    {
        private readonly IBranchQueryRepository _branchQueryRepository;
        private readonly IPresenceService _presenceService;

        public GetBranchUserDetailQueryHandler(
            IBranchQueryRepository branchQueryRepository,
            IPresenceService presenceService)
        {
            _branchQueryRepository = branchQueryRepository;
            _presenceService = presenceService;
        }

        public async Task<BranchUserDetailDto> Handle(
            GetBranchUserDetailQuery request,
            CancellationToken cancellationToken)
        {
            var actingRole = await _branchQueryRepository.GetUserBranchRoleAsync(
                request.BranchId,
                request.ActingUserId,
                cancellationToken);

            if ((int)actingRole < (int)BranchUserRole.Manager)
                throw new UnauthorizedAccessException("Bu şubedeki kullanıcı detayını görüntüleme yetkiniz yok.");

            var detail = await _branchQueryRepository.GetBranchUserDetailAsync(
                request.BranchId,
                request.TargetUserId,
                cancellationToken)
                ?? throw new NotFoundException(nameof(User), request.TargetUserId);

            var onlineMap = _presenceService.GetOnlineStatus(new[] { detail.UserId });
            detail.IsOnline = onlineMap.TryGetValue(detail.UserId, out var isOnline) && isOnline;

            BranchUserPermissionHelper.PopulateActionPermissions(detail, request.ActingUserId, actingRole);

            return detail;
        }
    }
}
