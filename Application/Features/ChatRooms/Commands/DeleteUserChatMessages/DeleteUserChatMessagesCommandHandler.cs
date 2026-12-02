using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.ChatRooms.Commands.DeleteUserChatMessages
{
    public class DeleteUserChatMessagesCommandHandler : IRequestHandler<DeleteUserChatMessagesCommand, int>
    {
        private readonly IChatRoomRepository _chatRoomRepository;
        private readonly IBranchQueryRepository _branchQueryRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;

        public DeleteUserChatMessagesCommandHandler(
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

        public async Task<int> Handle(
            DeleteUserChatMessagesCommand request,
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
                throw new UnauthorizedAccessException("Bu odada kullanıcının mesajlarını silme yetkiniz yok.");

            var messages = await _chatRoomRepository.GetMessagesByRoomAndSenderAsync(
                request.RoomId,
                request.TargetUserId,
                cancellationToken);

            if (messages.Count == 0)
                return 0;

            foreach (var message in messages)
            {
                message.SetDeleted();
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notificationService.SendNotificationToGroupAsync(
                $"chatroom:{room.Id}",
                "UserMessagesDeleted",
                new
                {
                    RoomId = room.Id,
                    UserId = request.TargetUserId,
                    DeletedCount = messages.Count
                });

            return messages.Count;
        }
    }
}
