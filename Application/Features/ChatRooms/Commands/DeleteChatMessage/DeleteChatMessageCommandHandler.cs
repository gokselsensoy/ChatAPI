using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.ChatRooms.Commands.DeleteChatMessage
{
    public class DeleteChatMessageCommandHandler : IRequestHandler<DeleteChatMessageCommand, bool>
    {
        private readonly IChatRoomRepository _chatRoomRepository;
        private readonly IBranchQueryRepository _branchQueryRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;

        public DeleteChatMessageCommandHandler(
            IChatRoomRepository chatRoomRepository,
            IBranchQueryRepository branchQueryRepository,
            IUnitOfWork unitOfWork,
            INotificationService notificationService)
        {
            _chatRoomRepository = chatRoomRepository;
            _branchQueryRepository = branchQueryRepository;
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
        }

        public async Task<bool> Handle(
            DeleteChatMessageCommand request,
            CancellationToken cancellationToken)
        {
            var room = await _chatRoomRepository.GetByIdAsync(request.RoomId, cancellationToken);
            if (room == null || room.IsDeleted)
                throw new NotFoundException(nameof(ChatRoom), request.RoomId);

            var canManage = await _branchQueryRepository.CanUserManageBranchAsync(
                request.ActingUserId,
                room.BranchId,
                cancellationToken);

            if (!canManage)
                throw new UnauthorizedAccessException("Bu odada mesaj silme yetkiniz yok.");

            var message = await _chatRoomRepository.GetMessageByIdAsync(request.MessageId, cancellationToken);
            if (message == null || message.ChatRoomId != request.RoomId)
                throw new NotFoundException(nameof(ChatRoomMessage), request.MessageId);

            message.SetDeleted();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notificationService.SendNotificationToGroupAsync(
                $"chatroom:{room.Id}",
                "MessageDeleted",
                new
                {
                    RoomId = room.Id,
                    MessageId = message.Id
                });

            return true;
        }
    }
}
