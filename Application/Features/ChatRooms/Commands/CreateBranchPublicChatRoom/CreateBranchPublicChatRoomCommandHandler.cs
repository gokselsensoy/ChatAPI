using Application.Abstractions.QueryRepositories;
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

        public CreateBranchPublicChatRoomCommandHandler(
            IBranchQueryRepository branchQueryRepository,
            IChatRoomRepository chatRoomRepository,
            IUnitOfWork unitOfWork)
        {
            _branchQueryRepository = branchQueryRepository;
            _chatRoomRepository = chatRoomRepository;
            _unitOfWork = unitOfWork;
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

            return chatRoom.Id;
        }
    }
}
