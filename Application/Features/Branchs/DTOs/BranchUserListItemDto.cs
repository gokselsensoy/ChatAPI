using Domain.Enums;

namespace Application.Features.Branchs.DTOs
{
    public class ActiveBranchBanDto
    {
        public string Reason { get; set; } = string.Empty;
        public DateTime? FinishTime { get; set; }
        public bool IsPermanent => !FinishTime.HasValue;
    }

    public class BranchUserListItemDto
    {
        public Guid UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? FileId { get; set; }
        public BranchUserRole Role { get; set; }
        public int RoleRank => (int)Role;
        public bool IsBrandOwner { get; set; }
        public bool IsCheckedIn { get; set; }
        public bool IsOnline { get; set; }
        public DateTime? LastSeenAt { get; set; }
        public bool IsBanned { get; set; }
        public ActiveBranchBanDto? ActiveBan { get; set; }
    }
}
