using MediatR;

namespace Application.Features.ChatRooms.Commands.MarkChatRoomAsRead
{
    public class MarkChatRoomAsReadCommand : IRequest
    {
        public Guid RoomId { get; set; }
        public Guid UserId { get; set; }
    }
}
