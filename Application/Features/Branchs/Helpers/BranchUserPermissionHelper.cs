using Application.Features.Branchs.DTOs;
using Domain.Enums;

namespace Application.Features.Branchs.Helpers
{
    public static class BranchUserPermissionHelper
    {
        public static void PopulateActionPermissions(
            BranchUserDetailDto detail,
            Guid actingUserId,
            BranchUserRole actingRole)
        {
            detail.IsSelf = detail.UserId == actingUserId;

            var actingRank = (int)actingRole;
            var targetRank = (int)detail.Role;

            var canActOnTarget = !detail.IsSelf
                && actingRank >= (int)BranchUserRole.Manager
                && actingRank > targetRank;

            detail.CanModerate = canActOnTarget;
            detail.CanManageRole = canActOnTarget && !detail.IsBanned;

            if (!detail.CanManageRole)
            {
                detail.AssignableRoles = new List<BranchUserRole>();
                return;
            }

            if (actingRole == BranchUserRole.BrandOwner)
            {
                detail.AssignableRoles = new List<BranchUserRole>
                {
                    BranchUserRole.Customer,
                    BranchUserRole.Staff,
                    BranchUserRole.Manager
                };
                return;
            }

            if (actingRole == BranchUserRole.Manager)
            {
                detail.AssignableRoles = new List<BranchUserRole>
                {
                    BranchUserRole.Customer,
                    BranchUserRole.Staff
                };
                return;
            }

            detail.AssignableRoles = new List<BranchUserRole>();
        }
    }
}
