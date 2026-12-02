using Application.Abstractions.Messaging;

namespace Application.Features.ChatRooms.Commands.DeleteChatMessage
{
    public class DeleteChatMessageCommand : ICommand<bool>
    {
        public Guid RoomId { get; set; }
        public Guid MessageId { get; set; }
        public Guid ActingUserId { get; set; }
    }
}
