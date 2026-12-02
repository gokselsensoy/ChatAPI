using Application.Features.ChatRooms.DTOs;
using MediatR;

namespace Application.Features.ChatRooms.Queries.GetBranchPublicRoomsForAdmin
{
    public class GetBranchPublicRoomsForAdminQuery : IRequest<List<ChatRoomDto>>
    {
        public Guid BranchId { get; set; }
        public Guid ActingUserId { get; set; }
        public string? SearchTerm { get; set; }
    }
}
