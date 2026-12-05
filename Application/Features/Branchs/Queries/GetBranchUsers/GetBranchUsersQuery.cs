using Application.Features.Branchs.DTOs;
using Application.Shared.Pagination;
using Domain.Enums;
using MediatR;

namespace Application.Features.Branchs.Queries.GetBranchUsers
{
    public class GetBranchUsersQuery : IRequest<PaginatedResponse<BranchUserListItemDto>>
    {
        public Guid BranchId { get; set; }
        public Guid ActingUserId { get; set; }
        public BranchUserFilterGroup Filter { get; set; } = BranchUserFilterGroup.All;
        public string? SearchTerm { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
