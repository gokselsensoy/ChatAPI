using Application.Features.Branchs.DTOs;
using MediatR;

namespace Application.Features.Branchs.Queries.GetBranchUserDetail
{
    public class GetBranchUserDetailQuery : IRequest<BranchUserDetailDto>
    {
        public Guid BranchId { get; set; }
        public Guid TargetUserId { get; set; }
        public Guid ActingUserId { get; set; }
    }
}
