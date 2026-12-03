using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.ChatRooms.Commands.DeleteChatRoom
{
    public class DeleteChatRoomCommandHandler : IRequestHandler<DeleteChatRoomCommand, DeleteChatRoomResult>
    {
        private readonly IChatRoomRepository _chatRoomRepository;
        private readonly IBranchQueryRepository _branchQueryRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;

        public DeleteChatRoomCommandHandler(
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

        public async Task<DeleteChatRoomResult> Handle(
            DeleteChatRoomCommand request,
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
                throw new UnauthorizedAccessException("Bu sohbet odasını silme yetkiniz yok.");

            var activePublicRoomCount = await _chatRoomRepository.CountActivePublicRoomsByBranchAsync(
                room.BranchId,
                cancellationToken);

            room.DeletePublicRoom(activePublicRoomCount);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var payload = new
            {
                RoomId = room.Id,
                BranchId = room.BranchId
            };

            await _notificationService.SendNotificationToGroupAsync(
                $"chatroom:{room.Id}",
                "ChatRoomDeleted",
                payload);

            await _notificationService.SendNotificationToGroupAsync(
                $"branch:{room.BranchId}",
                "ChatRoomDeleted",
                payload);

            return new DeleteChatRoomResult
            {
                Id = room.Id,
                BranchId = room.BranchId
            };
        }
    }
}
