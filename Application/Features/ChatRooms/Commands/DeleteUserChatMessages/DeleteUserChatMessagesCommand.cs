using Application.Abstractions.Messaging;

namespace Application.Features.ChatRooms.Commands.DeleteUserChatMessages
{
    public class DeleteUserChatMessagesCommand : ICommand<int>
    {
        public Guid RoomId { get; set; }
        public Guid TargetUserId { get; set; }
        public Guid ActingUserId { get; set; }
    }
}
