using Application.Abstractions.Messaging;

namespace Application.Features.ChatRooms.Commands.UpdateChatRoom
{
    public class UpdateChatRoomCommand : ICommand<UpdateChatRoomResult>
    {
        public Guid RoomId { get; set; }
        public Guid ActingUserId { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class UpdateChatRoomResult
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
