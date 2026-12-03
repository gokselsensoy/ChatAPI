using Application.Features.Branchs.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Features.Branchs.Commands.UpdateBranchUserRole
{
    public class UpdateBranchUserRoleCommand : IRequest<BranchUserDetailDto>
    {
        public Guid BranchId { get; set; }
        public Guid TargetUserId { get; set; }
        public Guid ActingUserId { get; set; }
        public BranchUserRole Role { get; set; }
    }
}
