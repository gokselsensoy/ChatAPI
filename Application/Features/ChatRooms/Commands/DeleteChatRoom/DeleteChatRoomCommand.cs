using Application.Abstractions.Messaging;

namespace Application.Features.ChatRooms.Commands.DeleteChatRoom
{
    public class DeleteChatRoomCommand : ICommand<DeleteChatRoomResult>
    {
        public Guid RoomId { get; set; }
        public Guid ActingUserId { get; set; }
    }

    public class DeleteChatRoomResult
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
    }
}
