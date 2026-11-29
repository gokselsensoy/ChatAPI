using Domain.Entities;
using Domain.Enums;
using Domain.Events.BranchEvents;
using Domain.Repositories;
using MediatR;

namespace Application.Features.Branchs.EventHandlers
{
    public class BranchCreatedDomainEventHandler : INotificationHandler<BranchCreatedDomainEvent>
    {
        private readonly IChatRoomRepository _chatRoomRepository;

        public BranchCreatedDomainEventHandler(IChatRoomRepository chatRoomRepository)
        {
            _chatRoomRepository = chatRoomRepository;
        }

        public Task Handle(BranchCreatedDomainEvent notification, CancellationToken cancellationToken)
        {
            var defaultPublicChatRoom = ChatRoom.Create(
                notification.BranchName,
                notification.BranchId,
                RoomType.Public
            );

            _chatRoomRepository.Add(defaultPublicChatRoom);

            return Task.CompletedTask;
        }
    }
}
