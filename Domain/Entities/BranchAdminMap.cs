using Domain.Enums;
using Domain.SeedWork;

namespace Domain.Entities
{
    public class BranchAdminMap : Entity
    {
        public Guid BranchId { get; private set; }
        public Guid UserId { get; private set; }
        public BranchStaffRole Role { get; private set; } = BranchStaffRole.Manager;

        public Branch? Branch { get; private set; }
        public User? User { get; private set; }

        private BranchAdminMap() { }

        public static BranchAdminMap Create(Guid branchId, Guid userId, BranchStaffRole role = BranchStaffRole.Manager)
        {
            if (branchId == Guid.Empty || userId == Guid.Empty)
                throw new ArgumentException("BranchId ve UserId geçerli olmalıdır.");

            if (!Enum.IsDefined(role))
                throw new ArgumentOutOfRangeException(nameof(role), "Geçersiz şube rolü.");

            return new BranchAdminMap
            {
                Id = Guid.NewGuid(),
                BranchId = branchId,
                UserId = userId,
                Role = role
            };
        }

        public void UpdateRole(BranchStaffRole role)
        {
            if (!Enum.IsDefined(role))
                throw new ArgumentOutOfRangeException(nameof(role), "Geçersiz şube rolü.");

            Role = role;
            UpdatedDate = DateTime.UtcNow;
        }
    }
}
