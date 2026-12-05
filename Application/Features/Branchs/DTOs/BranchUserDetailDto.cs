using Domain.Enums;

namespace Application.Features.Branchs.DTOs
{
    public class BranchUserDetailDto : BranchUserListItemDto
    {
        public DateTime? CheckedInAt { get; set; }
        public bool IsSelf { get; set; }
        public bool CanManageRole { get; set; }
        public bool CanModerate { get; set; }
        public List<BranchUserRole> AssignableRoles { get; set; } = new();
    }
}
