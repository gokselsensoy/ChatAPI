using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.ChatRooms.Commands.UpdateChatRoom
{
    public class UpdateChatRoomCommandHandler : IRequestHandler<UpdateChatRoomCommand, UpdateChatRoomResult>
    {
        private readonly IChatRoomRepository _chatRoomRepository;
        private readonly IBranchQueryRepository _branchQueryRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;

        public UpdateChatRoomCommandHandler(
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

        public async Task<UpdateChatRoomResult> Handle(
            UpdateChatRoomCommand request,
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
                throw new UnauthorizedAccessException("Bu sohbet odasını güncelleme yetkiniz yok.");

            room.UpdateDetails(request.Name.Trim(), room.RoomType);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var payload = new
            {
                RoomId = room.Id,
                BranchId = room.BranchId,
                Name = room.Name
            };

            await _notificationService.SendNotificationToGroupAsync(
                $"chatroom:{room.Id}",
                "ChatRoomUpdated",
                payload);

            await _notificationService.SendNotificationToGroupAsync(
                $"branch:{room.BranchId}",
                "ChatRoomUpdated",
                payload);

            return new UpdateChatRoomResult
            {
                Id = room.Id,
                BranchId = room.BranchId,
                Name = room.Name
            };
        }
    }
}
