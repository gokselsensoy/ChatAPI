using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Branchs.DTOs;
using Application.Features.Branchs.Helpers;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Branchs.Commands.UpdateBranchUserRole
{
    public class UpdateBranchUserRoleCommandHandler : IRequestHandler<UpdateBranchUserRoleCommand, BranchUserDetailDto>
    {
        private readonly IBranchRepository _branchRepository;
        private readonly IBranchQueryRepository _branchQueryRepository;
        private readonly IUserQueryRepository _userQueryRepository;
        private readonly IPresenceService _presenceService;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateBranchUserRoleCommandHandler(
            IBranchRepository branchRepository,
            IBranchQueryRepository branchQueryRepository,
            IUserQueryRepository userQueryRepository,
            IPresenceService presenceService,
            IUnitOfWork unitOfWork)
        {
            _branchRepository = branchRepository;
            _branchQueryRepository = branchQueryRepository;
            _userQueryRepository = userQueryRepository;
            _presenceService = presenceService;
            _unitOfWork = unitOfWork;
        }

        public async Task<BranchUserDetailDto> Handle(
            UpdateBranchUserRoleCommand request,
            CancellationToken cancellationToken)
        {
            var actingRole = await _branchQueryRepository.GetUserBranchRoleAsync(
                request.BranchId,
                request.ActingUserId,
                cancellationToken);

            if ((int)actingRole < (int)BranchUserRole.Manager)
                throw new UnauthorizedAccessException("Bu şubede kullanıcı rolü güncelleme yetkiniz yok.");

            if (request.TargetUserId == request.ActingUserId)
                throw new BranchDomainException("Kendi şube rolünüzü değiştiremezsiniz.");

            if (request.Role == BranchUserRole.BrandOwner)
                throw new BranchDomainException("Marka sahibi rolü bu ekrandan atanamaz.");

            var branch = await _branchRepository.GetByIdWithAdminMapsAsync(request.BranchId, cancellationToken)
                ?? throw new NotFoundException(nameof(Branch), request.BranchId);

            var targetUser = await _userQueryRepository.GetByIdAsync(request.TargetUserId, cancellationToken)
                ?? throw new NotFoundException(nameof(User), request.TargetUserId);

            var currentTargetDetail = await _branchQueryRepository.GetBranchUserDetailAsync(
                request.BranchId,
                targetUser.Id,
                cancellationToken)
                ?? throw new NotFoundException(nameof(User), request.TargetUserId);

            if (currentTargetDetail.IsBrandOwner || currentTargetDetail.Role == BranchUserRole.BrandOwner)
                throw new BranchDomainException("Marka sahibinin rolü değiştirilemez.");

            if ((int)actingRole <= (int)currentTargetDetail.Role)
                throw new BranchDomainException("Kendi yetki seviyenizdeki veya üstünüzdeki bir kullanıcının rolünü değiştiremezsiniz.");

            if ((int)actingRole <= (int)request.Role)
                throw new BranchDomainException("Kendi yetki seviyenizde veya üstünde bir rol atayamazsınız.");

            if (currentTargetDetail.IsBanned && request.Role != BranchUserRole.Customer)
                throw new BranchDomainException("Aktif yasağı bulunan bir kullanıcıya kadro rolü atanamaz. Önce yasağı kaldırın.");

            switch (request.Role)
            {
                case BranchUserRole.Manager:
                    branch.SetStaffRole(request.TargetUserId, BranchStaffRole.Manager);
                    break;
                case BranchUserRole.Staff:
                    branch.SetStaffRole(request.TargetUserId, BranchStaffRole.Staff);
                    break;
                case BranchUserRole.Customer:
                    branch.ClearStaffRole(request.TargetUserId);
                    break;
                default:
                    throw new BranchDomainException("Geçersiz şube rolü.");
            }

            _branchRepository.Update(branch);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var updatedDetail = await _branchQueryRepository.GetBranchUserDetailAsync(
                request.BranchId,
                request.TargetUserId,
                cancellationToken)
                ?? throw new NotFoundException(nameof(User), request.TargetUserId);

            var onlineMap = _presenceService.GetOnlineStatus(new[] { updatedDetail.UserId });
            updatedDetail.IsOnline = onlineMap.TryGetValue(updatedDetail.UserId, out var isOnline) && isOnline;

            BranchUserPermissionHelper.PopulateActionPermissions(updatedDetail, request.ActingUserId, actingRole);

            return updatedDetail;
        }
    }
}
