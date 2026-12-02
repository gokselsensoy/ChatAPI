using Application.Abstractions.Messaging;

namespace Application.Features.ChatRooms.Commands.CreateBranchPublicChatRoom
{
    public class CreateBranchPublicChatRoomCommand : ICommand<Guid>
    {
        public Guid BranchId { get; set; }
        public Guid ActingUserId { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
