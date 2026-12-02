using Application.Abstractions.QueryRepositories;
using Application.Exceptions;
using Application.Features.ChatRooms.DTOs;
using Domain.Entities;
using Domain.Repositories;
using MediatR;

namespace Application.Features.ChatRooms.Queries.SearchChatRoomUsers
{
    public class SearchChatRoomUsersQueryHandler : IRequestHandler<SearchChatRoomUsersQuery, List<ChatRoomSearchUserDto>>
    {
        private readonly IChatRoomRepository _chatRoomRepository;
        private readonly IChatRoomQueryRepository _chatRoomQueryRepository;
        private readonly IBranchQueryRepository _branchQueryRepository;

        public SearchChatRoomUsersQueryHandler(
            IChatRoomRepository chatRoomRepository,
            IChatRoomQueryRepository chatRoomQueryRepository,
            IBranchQueryRepository branchQueryRepository)
        {
            _chatRoomRepository = chatRoomRepository;
            _chatRoomQueryRepository = chatRoomQueryRepository;
            _branchQueryRepository = branchQueryRepository;
        }

        public async Task<List<ChatRoomSearchUserDto>> Handle(
            SearchChatRoomUsersQuery request,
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
                throw new UnauthorizedAccessException("Bu sohbet odasında kullanıcı arama yetkiniz yok.");

            return await _chatRoomQueryRepository.SearchUsersInRoomForAdminAsync(
                request.RoomId,
                request.Query,
                cancellationToken);
        }
    }
}
