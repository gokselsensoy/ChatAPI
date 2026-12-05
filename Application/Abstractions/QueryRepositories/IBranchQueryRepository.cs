using Application.Features.Branchs.DTOs;
using Application.Shared.Pagination;
using Domain.Enums;
using System.Collections.Generic;

namespace Application.Abstractions.QueryRepositories
{
    public interface IBranchQueryRepository
    {
        Task<BranchDto?> GetByIdAsync(Guid branchId, CancellationToken cancellationToken = default);

        Task<PaginatedResponse<BranchDto>> GetBranchesByBrandIdAsync(
            Guid brandId,
            PaginatedRequest pagination,
            string? searchTerm = null,
            CancellationToken cancellationToken = default);

        Task<NearbyBranchesResponse> GetNearbyBranchesAsync(
            decimal latitude,
            decimal longitude,
            int distanceInMeters,
            Guid? currentUserId,
            IReadOnlyList<BranchTag>? tags,
            PaginatedRequest pagination,
            BranchType? branchType = null,
            bool onlyCheckInAvailable = false,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Marka sahibi veya şube müdürü (BranchAdminMap Role == Manager) ise true döner.
        /// Çalışan (Staff) rolü moderasyon/yönetim yetkisine sahip değildir.
        /// </summary>
        Task<bool> CanUserManageBranchAsync(Guid userId, Guid branchId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Kullanıcının belirtilen şubedeki rolünü (BrandOwner > Manager > Staff > Customer) döner.
        /// </summary>
        Task<BranchUserRole> GetUserBranchRoleAsync(Guid branchId, Guid userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Şubede "Admin" rozeti gösterecek yetkili kullanıcı Id'leri (marka sahibi + şube müdürleri).
        /// </summary>
        Task<HashSet<Guid>> GetBranchPrivilegedUserIdsAsync(Guid branchId, CancellationToken cancellationToken = default);

        Task<Guid?> GetBrandOwnerUserIdForBranchAsync(Guid branchId, CancellationToken cancellationToken = default);

        Task<List<BranchAdminListItemDto>> GetBranchAdminsAsync(Guid branchId, CancellationToken cancellationToken = default);

        Task<PaginatedResponse<BranchUserListItemDto>> GetBranchUsersAsync(
            Guid branchId,
            BranchUserFilterGroup filter,
            string? searchTerm,
            PaginatedRequest pagination,
            CancellationToken cancellationToken = default);

        Task<BranchUserDetailDto?> GetBranchUserDetailAsync(
            Guid branchId,
            Guid targetUserId,
            CancellationToken cancellationToken = default);

        Task<bool> IsUserBrandOwnerAsync(Guid userId, CancellationToken cancellationToken = default);
    }
}
