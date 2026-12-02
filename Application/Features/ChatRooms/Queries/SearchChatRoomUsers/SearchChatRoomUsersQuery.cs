using Application.Features.ChatRooms.DTOs;
using MediatR;

namespace Application.Features.ChatRooms.Queries.SearchChatRoomUsers
{
    public class SearchChatRoomUsersQuery : IRequest<List<ChatRoomSearchUserDto>>
    {
        public Guid RoomId { get; set; }
        public Guid ActingUserId { get; set; }
        public string? Query { get; set; }
    }
}
