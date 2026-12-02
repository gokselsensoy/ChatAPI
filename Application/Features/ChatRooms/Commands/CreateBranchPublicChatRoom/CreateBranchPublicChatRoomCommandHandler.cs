using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.ChatRooms.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.ChatRooms.Commands.CreateBranchPublicChatRoom
{
    public class CreateBranchPublicChatRoomCommandHandler : IRequestHandler<CreateBranchPublicChatRoomCommand, Guid>
    {
        private readonly IBranchQueryRepository _branchQueryRepository;
        private readonly IChatRoomRepository _chatRoomRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;
        private readonly IPresenceService _presenceService;

        public CreateBranchPublicChatRoomCommandHandler(
            IBranchQueryRepository branchQueryRepository,
            IChatRoomRepository chatRoomRepository,
            IUnitOfWork unitOfWork,
            INotificationService notificationService,
            IPresenceService presenceService)
        {
            _branchQueryRepository = branchQueryRepository;
            _chatRoomRepository = chatRoomRepository;
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
            _presenceService = presenceService;
        }

        public async Task<Guid> Handle(
            CreateBranchPublicChatRoomCommand request,
            CancellationToken cancellationToken)
        {
            var canManage = await _branchQueryRepository.CanUserManageBranchAsync(
                request.ActingUserId,
                request.BranchId,
                cancellationToken);

            if (!canManage)
                throw new UnauthorizedAccessException("Bu şubede sohbet odası oluşturma yetkiniz yok.");

            var chatRoom = ChatRoom.Create(
                request.Name.Trim(),
                request.BranchId,
                RoomType.Public);

            chatRoom.JoinPublicRoomAsAdmin(request.ActingUserId);

            _chatRoomRepository.Add(chatRoom);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var onlineMap = _presenceService.GetOnlineStatus(new[] { request.ActingUserId });
            var isCreatorOnline = onlineMap.TryGetValue(request.ActingUserId, out var online) && online;

            var createdRoomDto = new ChatRoomDto
            {
                Id = chatRoom.Id,
                Name = chatRoom.Name,
                RoomType = chatRoom.RoomType.ToString(),
                BranchId = chatRoom.BranchId,
                MemberCount = 1,
                OnlineMemberCount = isCreatorOnline ? 1 : 0,
                HasNew = false,
                UnreadCount = 0
            };

            await _notificationService.SendNotificationToGroupAsync(
                $"branch:{request.BranchId}",
                "BranchPublicRoomCreated",
                createdRoomDto);

            return chatRoom.Id;
        }
    }
}
