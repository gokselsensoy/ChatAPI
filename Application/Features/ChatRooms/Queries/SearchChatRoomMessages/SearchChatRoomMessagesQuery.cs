using Application.Features.ChatRooms.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.ChatRooms.Queries.SearchChatRoomMessages
{
    public class SearchChatRoomMessagesQuery : PaginatedRequest, IRequest<PaginatedResponse<ChatRoomMessageDto>>
    {
        public Guid RoomId { get; set; }
        public Guid ActingUserId { get; set; }
        public string? SearchTerm { get; set; }
        public Guid? SenderUserId { get; set; }
    }
}
